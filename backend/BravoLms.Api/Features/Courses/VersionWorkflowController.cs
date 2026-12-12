using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Courses;

public record CheckResult(bool Valid, List<ContentIssue> Issues);

public record ReviewDecisionRequest([MaxLength(1000)] string? Note);

public record NewVersionRequest([MaxLength(1000)] string? ChangeNote);

public record ArchiveCourseRequest([Required, MaxLength(1000)] string Reason);

public record PendingReview(int CourseVersionId, int CourseId, string CourseCode, string CourseName, string DeliveryMode,
    int VersionNo, string? ChangeNote, string? SubmittedBy, DateTime? SubmittedAt);

public record HistoryItem(DateTime At, string Action, int? VersionNo, string? UserName, string? Note);

/// <summary>
/// AD01 — gửi duyệt, yêu cầu chỉnh sửa, xuất bản, phiên bản mới, ngừng công bố (FR02-07 → FR02-10).
/// Nháp → Chờ duyệt (GV/QLĐT, phải qua bộ kiểm tra) → Nháp (QLĐT trả về, có phản hồi) hoặc Đã xuất bản (QLĐT).
/// QLĐT được đăng thẳng từ Nháp (<see cref="PublishNow"/>).
/// Xuất bản bản mới thì bản xuất bản cũ chuyển Lưu trữ; ghi danh cũ vẫn trỏ phiên bản cũ (BR-10).
/// Lịch sử thao tác ghi AuditLogs (EntityType = CourseVersion), không lưu thành cột.
/// </summary>
[ApiController]
[Route("api")]
[Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
public class VersionWorkflowController(AppDbContext db, ScopeService scope, VersionAccess access, AuditService audit,
    Notifier notifier) : ControllerBase
{
    private const string Entity = "CourseVersion";

    /// <summary>Chạy bộ kiểm tra gửi duyệt mà không đổi trạng thái (nút "Kiểm tra" trên trình soạn).</summary>
    [HttpGet("course-versions/{vid:int}/check")]
    public async Task<CheckResult> Check(int vid, CancellationToken ct)
    {
        var v = await access.LoadAsync(vid, forEdit: false, ct);
        var issues = await ValidateAsync(v, ct);
        return new CheckResult(issues.Count == 0, issues);
    }

    /// <summary>Gửi duyệt (AD01 bước 8–10). Không hợp lệ → 422 kèm danh sách lỗi, vẫn ở Nháp (AD01-A2).</summary>
    [HttpPost("course-versions/{vid:int}/submit")]
    public async Task<VersionSummary> Submit(int vid, CancellationToken ct)
    {
        var v = await access.LoadAsync(vid, forEdit: true, ct);
        var course = await CourseOfAsync(v, ct);
        EnsureCourseActive(course);
        await EnsureValidAsync(v, ct);

        v.Status = VersionStatus.Pending;
        v.ReviewNote = null; // phản hồi lần trước đã xử lý; vẫn tra được trong lịch sử (AuditLogs)
        audit.Log("VERSION_SUBMIT", Entity, vid, note: $"{course.Code} v{v.VersionNo}");
        notifier.Send(await notifier.TrainingManagersAsync(ct), NotificationTypes.Review,
            $"Khóa {course.Code} – {course.Name} (bản {v.VersionNo}) đang chờ duyệt",
            v.ChangeNote, NotificationRefs.CourseVersion, vid);
        await db.SaveChangesAsync(ct);
        return Summary(v);
    }

    /// <summary>QLĐT yêu cầu chỉnh sửa (AD01-A3): bắt buộc phản hồi; về Nháp; báo GV phụ trách.</summary>
    [HttpPost("course-versions/{vid:int}/return")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<VersionSummary> Return(int vid, ReviewDecisionRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Note)) throw new BusinessException("Nhập nội dung cần chỉnh sửa để gửi giảng viên.");
        var v = await LoadPendingAsync(vid, ct);
        var course = await CourseOfAsync(v, ct);

        v.Status = VersionStatus.Draft;
        v.ReviewNote = req.Note.Trim();
        audit.Log("VERSION_RETURN", Entity, vid, note: v.ReviewNote);
        notifier.Send(await notifier.CourseInstructorsAsync(course.CourseId, ct), NotificationTypes.Review,
            $"Khóa {course.Code} (bản {v.VersionNo}) cần chỉnh sửa", v.ReviewNote, NotificationRefs.CourseVersion, vid);
        await db.SaveChangesAsync(ct);
        return Summary(v);
    }

    /// <summary>
    /// QLĐT xác nhận xuất bản (AD01 bước 12–14). Kiểm tra lại cấu hình; bản đang xuất bản (nếu có) → Lưu trữ
    /// trong cùng giao dịch để giữ "mỗi khóa tối đa một bản xuất bản" (UX_CourseVersions_OnePublished).
    /// </summary>
    [HttpPost("course-versions/{vid:int}/publish")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<VersionSummary> Publish(int vid, ReviewDecisionRequest req, CancellationToken ct)
    {
        var v = await LoadPendingAsync(vid, ct);
        return await PublishAsync(v, req.Note, null, ct);
    }

    /// <summary>
    /// QLĐT đăng ngay phiên bản Nháp, không phải tự gửi rồi tự duyệt. Nội dung vẫn qua đúng bộ kiểm tra của bước gửi duyệt;
    /// nhật ký ghi rõ là đăng ngay. Giảng viên vẫn phải gửi duyệt.
    /// </summary>
    [HttpPost("course-versions/{vid:int}/publish-now")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<VersionSummary> PublishNow(int vid, CancellationToken ct)
    {
        var v = await access.LoadAsync(vid, forEdit: true, ct);
        return await PublishAsync(v, null, "Đăng ngay, không qua gửi duyệt", ct);
    }

    private async Task<VersionSummary> PublishAsync(CourseVersion v, string? note, string? auditNote, CancellationToken ct)
    {
        var course = await CourseOfAsync(v, ct);
        EnsureCourseActive(course);
        await EnsureValidAsync(v, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var old = await db.CourseVersions
            .Where(x => x.CourseId == v.CourseId && x.Status == VersionStatus.Published).ToListAsync(ct);
        foreach (var o in old)
        {
            o.Status = VersionStatus.Archived;
            audit.Log("VERSION_ARCHIVE", Entity, o.CourseVersionId, note: $"Thay bằng bản {v.VersionNo}");
        }
        await db.SaveChangesAsync(ct);

        v.Status = VersionStatus.Published;
        v.PublishedAt = DateTime.UtcNow;
        v.ReviewNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        audit.Log("VERSION_PUBLISH", Entity, v.CourseVersionId, note: auditNote ?? v.ReviewNote);
        notifier.Send(await notifier.CourseInstructorsAsync(course.CourseId, ct), NotificationTypes.Publish,
            $"Khóa {course.Code} – {course.Name} (bản {v.VersionNo}) đã được xuất bản", v.ReviewNote,
            NotificationRefs.CourseVersion, v.CourseVersionId);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Summary(v);
    }

    /// <summary>
    /// Tạo phiên bản mới bằng cách sao chép bản xuất bản gần nhất (hoặc bản mới nhất nếu chưa xuất bản lần nào):
    /// chương, hoạt động (ánh xạ lại tiên quyết) và câu hỏi. Mỗi khóa chỉ một bản đang soạn/chờ duyệt.
    /// </summary>
    [HttpPost("courses/{courseId:int}/versions")]
    public async Task<VersionSummary> NewVersion(int courseId, NewVersionRequest req, CancellationToken ct)
    {
        await scope.EnsureCanManageCourseAsync(courseId, ct);
        var course = await db.Courses.SingleOrDefaultAsync(c => c.CourseId == courseId, ct)
                     ?? throw new BusinessException("Không tìm thấy khóa đào tạo.", StatusCodes.Status404NotFound);
        EnsureCourseActive(course);
        var versions = await db.CourseVersions.AsNoTracking().Where(x => x.CourseId == courseId).ToListAsync(ct);
        if (versions.Any(x => x.Status is VersionStatus.Draft or VersionStatus.Pending))
            throw new BusinessException("Khóa đang có phiên bản Nháp hoặc Chờ duyệt; hoàn tất phiên bản đó trước.", StatusCodes.Status409Conflict);

        var source = versions.Where(x => x.Status == VersionStatus.Published).MaxBy(x => x.VersionNo)
                     ?? versions.MaxBy(x => x.VersionNo)!;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var copy = new CourseVersion
        {
            CourseId = courseId, VersionNo = versions.Max(x => x.VersionNo) + 1, Status = VersionStatus.Draft,
            EstimatedHours = source.EstimatedHours, DefaultCompletionDays = source.DefaultCompletionDays,
            ChangeNote = string.IsNullOrWhiteSpace(req.ChangeNote) ? null : req.ChangeNote.Trim(),
        };
        db.CourseVersions.Add(copy);
        await db.SaveChangesAsync(ct);
        await CopyContentAsync(source.CourseVersionId, copy.CourseVersionId, ct);
        audit.Log("VERSION_CREATE", Entity, copy.CourseVersionId, note: $"Sao chép từ bản {source.VersionNo}");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Summary(copy);
    }

    /// <summary>Ngừng công bố khóa (FR02-10): không đưa vào triển khai/ghi danh mới; lịch sử và bản xuất bản giữ nguyên.</summary>
    [HttpPost("courses/{courseId:int}/archive")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> Archive(int courseId, ArchiveCourseRequest req, CancellationToken ct)
    {
        var c = await db.Courses.SingleOrDefaultAsync(x => x.CourseId == courseId, ct)
                ?? throw new BusinessException("Không tìm thấy khóa đào tạo.", StatusCodes.Status404NotFound);
        if (c.Status == CourseStatus.Archived) throw new BusinessException("Khóa đào tạo đã ngừng hoạt động.");
        c.Status = CourseStatus.Archived;
        audit.Log("COURSE_ARCHIVE", "Course", courseId, note: req.Reason.Trim());
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("courses/{courseId:int}/restore")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> Restore(int courseId, CancellationToken ct)
    {
        var c = await db.Courses.SingleOrDefaultAsync(x => x.CourseId == courseId, ct)
                ?? throw new BusinessException("Không tìm thấy khóa đào tạo.", StatusCodes.Status404NotFound);
        if (c.Status != CourseStatus.Archived) throw new BusinessException("Khóa đào tạo đang hoạt động.");
        c.Status = CourseStatus.Active;
        audit.Log("COURSE_RESTORE", "Course", courseId);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Danh sách phiên bản chờ duyệt cho QLĐT, cũ nhất trước.</summary>
    [HttpGet("reviews/pending")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<List<PendingReview>> Pending(CancellationToken ct)
    {
        var rows = await (from v in db.CourseVersions
                          join c in db.Courses on v.CourseId equals c.CourseId
                          where v.Status == VersionStatus.Pending
                          let submit = db.AuditLogs.Where(l => l.EntityType == Entity && l.EntityId == v.CourseVersionId
                                                               && l.Action == "VERSION_SUBMIT")
                              .OrderByDescending(l => l.AuditLogId).FirstOrDefault()
                          select new
                          {
                              v.CourseVersionId, c.CourseId, c.Code, c.Name, c.DeliveryMode, v.VersionNo, v.ChangeNote,
                              SubmittedBy = submit == null ? null : db.Users.Where(u => u.UserId == submit.UserId).Select(u => u.FullName).FirstOrDefault(),
                              SubmittedAt = submit == null ? (DateTime?)null : submit.CreatedAt,
                          }).ToListAsync(ct);
        return rows.OrderBy(r => r.SubmittedAt)
            .Select(r => new PendingReview(r.CourseVersionId, r.CourseId, r.Code, r.Name, r.DeliveryMode, r.VersionNo,
                r.ChangeNote, r.SubmittedBy, r.SubmittedAt)).ToList();
    }

    /// <summary>Lịch sử tạo/gửi duyệt/trả về/xuất bản của mọi phiên bản và thao tác trên khóa (từ AuditLogs).</summary>
    [HttpGet("courses/{courseId:int}/history")]
    public async Task<List<HistoryItem>> History(int courseId, CancellationToken ct)
    {
        await scope.EnsureCanManageCourseAsync(courseId, ct);
        var versions = await db.CourseVersions.Where(v => v.CourseId == courseId)
            .ToDictionaryAsync(v => (long)v.CourseVersionId, v => v.VersionNo, ct);
        var ids = versions.Keys.ToList();
        var logs = await (from l in db.AuditLogs
                          where (l.EntityType == Entity && l.EntityId != null && ids.Contains(l.EntityId.Value))
                                || (l.EntityType == "Course" && l.EntityId == courseId)
                          orderby l.AuditLogId descending
                          select new { l.CreatedAt, l.Action, l.EntityType, l.EntityId, l.Note,
                                       UserName = db.Users.Where(u => u.UserId == l.UserId).Select(u => u.FullName).FirstOrDefault() })
            .Take(200).ToListAsync(ct);
        return logs.Select(l => new HistoryItem(l.CreatedAt, l.Action,
            l.EntityType == Entity ? versions.GetValueOrDefault(l.EntityId!.Value) : null, l.UserName, l.Note)).ToList();
    }

    // ───────── hỗ trợ ─────────

    private async Task<CourseVersion> LoadPendingAsync(int vid, CancellationToken ct)
    {
        var v = await access.LoadAsync(vid, forEdit: false, ct);
        if (v.Status != VersionStatus.Pending)
            throw new BusinessException("Phiên bản không ở trạng thái Chờ duyệt.", StatusCodes.Status409Conflict);
        return v;
    }

    private Task<Course> CourseOfAsync(CourseVersion v, CancellationToken ct) =>
        db.Courses.SingleAsync(c => c.CourseId == v.CourseId, ct);

    private static void EnsureCourseActive(Course c)
    {
        if (c.Status == CourseStatus.Archived)
            throw new BusinessException("Khóa đào tạo đã ngừng hoạt động; khôi phục khóa trước khi thao tác.", StatusCodes.Status409Conflict);
    }

    private async Task EnsureValidAsync(CourseVersion v, CancellationToken ct)
    {
        var issues = await ValidateAsync(v, ct);
        if (issues.Count > 0)
            throw new BusinessException($"Nội dung chưa đủ điều kiện gửi duyệt ({issues.Count} lỗi).",
                StatusCodes.Status422UnprocessableEntity, "CONTENT_INVALID", issues);
    }

    private async Task<List<ContentIssue>> ValidateAsync(CourseVersion v, CancellationToken ct)
    {
        var course = await db.Courses.AsNoTracking().SingleAsync(c => c.CourseId == v.CourseId, ct);
        var hasInstructor = await db.InstructorAssignments.AnyAsync(a => a.CourseId == v.CourseId, ct);
        var modules = await db.Modules.AsNoTracking().Where(m => m.CourseVersionId == v.CourseVersionId)
            .OrderBy(m => m.SortOrder).Select(m => new ModuleCheck(m.ModuleId, m.Title)).ToListAsync(ct);
        var activities = await db.LearningActivities.AsNoTracking().Where(a => a.CourseVersionId == v.CourseVersionId)
            .OrderBy(a => a.SortOrder).ToListAsync(ct);
        var quizIds = activities.Where(a => a.ActivityType == ActivityTypes.Quiz).Select(a => a.ActivityId).ToList();
        var questions = await db.Questions.AsNoTracking().Where(q => quizIds.Contains(q.ActivityId)).ToListAsync(ct);
        var checks = activities.Select(a =>
        {
            var qs = questions.Where(q => q.ActivityId == a.ActivityId).ToList();
            return new ActivityCheck(a.ActivityId, a.ModuleId, a.Title, a.ActivityType, a.IsRequired,
                a.ContentPath is not null || a.DocumentVersionId is not null, a.VideoDurationSec, a.PassScore, a.Instructions,
                qs.Count, qs.Count(q => QuestionRules.Validate(q.QuestionType, q.Content, QuestionRules.FromJson(q.OptionsJson)) is not null));
        }).ToList();
        return SubmitRules.Validate(course.DeliveryMode, v.EstimatedHours, hasInstructor, modules, checks);
    }

    /// <summary>Sao chép sâu nội dung phiên bản: chương → hoạt động → câu hỏi; tiên quyết ánh xạ sang hoạt động mới.</summary>
    private async Task CopyContentAsync(int fromVid, int toVid, CancellationToken ct)
    {
        var modules = await db.Modules.AsNoTracking().Where(m => m.CourseVersionId == fromVid).ToListAsync(ct);
        var activities = await db.LearningActivities.AsNoTracking().Where(a => a.CourseVersionId == fromVid).ToListAsync(ct);
        var activityIds = activities.Select(a => a.ActivityId).ToList();
        var questions = await db.Questions.AsNoTracking().Where(q => activityIds.Contains(q.ActivityId)).ToListAsync(ct);

        var moduleMap = modules.ToDictionary(m => m.ModuleId, m => new Module { CourseVersionId = toVid, Title = m.Title, SortOrder = m.SortOrder });
        db.Modules.AddRange(moduleMap.Values);
        await db.SaveChangesAsync(ct);

        var activityMap = activities.ToDictionary(a => a.ActivityId, a => new LearningActivity
        {
            ModuleId = moduleMap[a.ModuleId].ModuleId, CourseVersionId = toVid, Title = a.Title, Description = a.Description,
            ActivityType = a.ActivityType, IsRequired = a.IsRequired, SortOrder = a.SortOrder, EstimatedMinutes = a.EstimatedMinutes,
            ContentPath = a.ContentPath, DocumentVersionId = a.DocumentVersionId, VideoDurationSec = a.VideoDurationSec,
            MinWatchPercent = a.MinWatchPercent, RequireReadConfirm = a.RequireReadConfirm, TimeLimitMinutes = a.TimeLimitMinutes,
            MaxAttempts = a.MaxAttempts, Instructions = a.Instructions, DueOffsetDays = a.DueOffsetDays,
            AllowResubmit = a.AllowResubmit, PassScore = a.PassScore, RequireAttendance = a.RequireAttendance,
        });
        db.LearningActivities.AddRange(activityMap.Values);
        await db.SaveChangesAsync(ct);

        foreach (var a in activities.Where(a => a.PrerequisiteActivityId is not null))
            activityMap[a.ActivityId].PrerequisiteActivityId = activityMap[a.PrerequisiteActivityId!.Value].ActivityId;
        db.Questions.AddRange(questions.Select(q => new Question
        {
            ActivityId = activityMap[q.ActivityId].ActivityId, QuestionType = q.QuestionType, Content = q.Content,
            OptionsJson = q.OptionsJson, SortOrder = q.SortOrder,
        }));
        await db.SaveChangesAsync(ct);
    }

    private static VersionSummary Summary(CourseVersion v) => new(v.CourseVersionId, v.VersionNo, v.Status, v.EstimatedHours,
        v.DefaultCompletionDays, v.ChangeNote, v.ReviewNote, v.PublishedAt, v.CreatedAt);
}
