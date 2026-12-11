using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Learning;

public record CatalogFilter(string? Q = null, int? CategoryId = null, string? Mode = null, bool? OpenOnly = null, int Page = 1, int PageSize = 20);

/// <summary>Ghi danh hiện tại của tôi cho khóa (đang hiệu lực), hoặc lần Đạt gần nhất.</summary>
public record MyCourseState(int? ActiveEnrollmentId, string? ActiveStatus, string? ActiveClassCode, decimal? ActiveProgress, DateTime? PassedAt);

public record CatalogItem(
    int CourseId, string Code, string Name, int CategoryId, string CategoryName, string DeliveryMode, string? Description,
    decimal? EstimatedHours, int? DefaultCompletionDays, int ActivityCount,
    bool OpenForMe, DateTime? OpenUntil, int OpenClassCount, MyCourseState Mine);

public record CatalogActivity(int ActivityId, string Title, string ActivityType, bool IsRequired, int? EstimatedMinutes);
public record CatalogModule(int ModuleId, string Title, CatalogActivity[] Activities);
public record CatalogSession(int SessionId, string ActivityTitle, DateTime StartTime, DateTime EndTime, string? Location, bool Online, string Status);
public record CatalogClass(
    int ClassId, string Code, string Name, DateOnly StartDate, DateOnly EndDate, int? Capacity, int EnrolledCount, int? SeatsLeft,
    string Status, string[] Instructors, DateTime? OpenUntil, CatalogSession[] Sessions);

public record CatalogDetail(
    CatalogItem Course, string? Objectives, string? TargetAudience, int VersionNo, CatalogModule[] Outline,
    CatalogClass[] Classes, string? RegisterBlock);

public record RegisterRequest(int CourseId, int? ClassId);
public record RegisterResult(int EnrollmentId, string CourseCode, string? ClassCode, DateOnly? DueDate);

/// <summary>
/// Khám phá và tự đăng ký (FR03-06 → FR03-08, AD03). Hiện mọi khóa đang công bố có bản xuất bản; chỉ đăng ký được khi
/// có dòng mở đăng ký đang hiệu lực cho mình. Kiểm tra lại mọi điều kiện lúc xác nhận; giữ chỗ lớp bằng UPDATE có điều kiện.
/// </summary>
[ApiController]
[Route("api/catalog")]
[Authorize(Roles = RoleCodes.Employee)]
public class CatalogController(AppDbContext db, ScopeService scope, LearningService learning, AuditService audit) : ControllerBase
{
    private static readonly string[] EnrollableClassStatuses = { ClassStatus.Scheduled, ClassStatus.InProgress };

    [HttpGet]
    public async Task<PagedResult<CatalogItem>> List([FromQuery] CatalogFilter f, CancellationToken ct)
    {
        var items = await ItemsAsync(null, ct);
        if (f.CategoryId is { } cat)
        {
            var parents = await db.Categories.Select(c => new { c.CategoryId, c.ParentId }).ToListAsync(ct);
            var ids = OrgRules.WithDescendants(parents.ToDictionary(c => c.CategoryId, c => c.ParentId), new[] { cat });
            items = items.Where(i => ids.Contains(i.CategoryId)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(f.Mode)) items = items.Where(i => i.DeliveryMode == f.Mode).ToList();
        if (f.OpenOnly == true) items = items.Where(i => i.OpenForMe || i.OpenClassCount > 0).ToList();
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var words = f.Q.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Fold).ToArray();
            items = items.Where(i => words.All(w => Fold($"{i.Code} {i.Name} {i.Description}").Contains(w))).ToList();
        }
        var q = new PageQuery(f.Page, f.PageSize);
        var ordered = items.OrderByDescending(i => i.OpenForMe || i.OpenClassCount > 0).ThenBy(i => i.Code).ToList();
        return new PagedResult<CatalogItem>(ordered.Skip((q.SafePage - 1) * q.SafePageSize).Take(q.SafePageSize).ToList(),
            ordered.Count, q.SafePage, q.SafePageSize);
    }

    [HttpGet("{courseId:int}")]
    public async Task<CatalogDetail> Detail(int courseId, CancellationToken ct)
    {
        var item = (await ItemsAsync(courseId, ct)).SingleOrDefault()
                   ?? throw new BusinessException("Khóa học không tồn tại hoặc chưa được công bố.", StatusCodes.Status404NotFound);
        var course = await db.Courses.AsNoTracking().SingleAsync(c => c.CourseId == courseId, ct);
        var version = await PublishedVersionAsync(courseId, ct);
        var modules = await db.Modules.Where(m => m.CourseVersionId == version.CourseVersionId).OrderBy(m => m.SortOrder)
            .Select(m => new CatalogModule(m.ModuleId, m.Title,
                m.Activities.OrderBy(a => a.SortOrder)
                    .Select(a => new CatalogActivity(a.ActivityId, a.Title, a.ActivityType, a.IsRequired, a.EstimatedMinutes)).ToArray()))
            .ToArrayAsync(ct);

        var classes = Array.Empty<CatalogClass>();
        if (course.DeliveryMode == DeliveryModes.Blended)
        {
            var open = (await learning.OpenRowsForMeAsync(ct)).Where(t => t.ClassId != null)
                .GroupBy(t => t.ClassId!.Value).ToDictionary(g => g.Key, g => g.Max(t => t.OpenUntil ?? DateTime.MaxValue));
            var openIds = open.Keys.ToArray();
            var rows = await db.Classes.AsNoTracking()
                .Where(c => c.CourseId == courseId && openIds.Contains(c.ClassId) && EnrollableClassStatuses.Contains(c.Status))
                .OrderBy(c => c.StartDate).ToListAsync(ct);
            var classIds = rows.Select(c => c.ClassId).ToArray();
            var sessions = await db.ClassSessions.Where(s => classIds.Contains(s.ClassId) && s.Status != SessionStatus.Cancelled)
                .OrderBy(s => s.StartTime)
                .Select(s => new
                {
                    s.ClassId, Dto = new CatalogSession(s.SessionId,
                        db.LearningActivities.Where(a => a.ActivityId == s.ActivityId).Select(a => a.Title).First(),
                        s.StartTime, s.EndTime, s.Location, s.MeetingUrl != null, s.Status),
                }).ToListAsync(ct);
            var instructors = await db.InstructorAssignments.Where(i => i.ClassId != null && classIds.Contains(i.ClassId.Value))
                .OrderByDescending(i => i.IsPrimary)
                .Select(i => new { ClassId = i.ClassId!.Value, Name = db.Users.Where(u => u.UserId == i.UserId).Select(u => u.FullName).First() })
                .ToListAsync(ct);
            classes = rows.Select(c => new CatalogClass(c.ClassId, c.Code, c.Name, c.StartDate, c.EndDate, c.Capacity, c.EnrolledCount,
                c.Capacity is { } cap ? Math.Max(0, cap - c.EnrolledCount) : null, c.Status,
                instructors.Where(i => i.ClassId == c.ClassId).Select(i => i.Name).ToArray(),
                open[c.ClassId] == DateTime.MaxValue ? null : open[c.ClassId],
                sessions.Where(s => s.ClassId == c.ClassId).Select(s => s.Dto).ToArray())).ToArray();
        }

        string? block = null;
        if (item.Mine.ActiveEnrollmentId is not null) block = "Bạn đang có lượt ghi danh hiệu lực cho khóa này.";
        else if (course.DeliveryMode == DeliveryModes.Blended && classes.Length == 0) block = "Khóa chưa có lớp nào mở đăng ký cho bạn."; // AD03-A2
        else if (course.DeliveryMode == DeliveryModes.SelfPaced && !item.OpenForMe) block = "Khóa chưa mở đăng ký cho bạn.";

        return new CatalogDetail(item, course.Objectives, course.TargetAudience, version.VersionNo, modules, classes, block);
    }

    /// <summary>
    /// Xác nhận đăng ký (AD03 bước 7–10). Kiểm tra lại: còn mở cho mình, khóa còn công bố, không có ghi danh đang hiệu lực
    /// (BR-15, kể cả do giao học), lớp còn nhận học viên và còn chỗ. Ghi danh gắn bản xuất bản hiện hành (Self-paced)
    /// hoặc đúng phiên bản của lớp (BR-02), nguồn <c>SELF</c>; dòng mở đăng ký đã dùng ghi ở AuditLogs.
    /// </summary>
    [HttpPost("register")]
    public async Task<RegisterResult> Register(RegisterRequest req, CancellationToken ct)
    {
        var uid = scope.UserId;
        var course = await db.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.CourseId == req.CourseId, ct)
                     ?? throw new BusinessException("Không tìm thấy khóa học.", StatusCodes.Status404NotFound);
        if (course.Status != CourseStatus.Active) throw new BusinessException("Khóa học đã ngừng công bố.", code: "COURSE_ARCHIVED");
        if (await db.Enrollments.AnyAsync(e => e.UserId == uid && e.CourseId == course.CourseId
                                               && (e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress), ct))
            throw AlreadyEnrolled();

        var open = await learning.OpenRowsForMeAsync(ct);
        var today = ClassRules.Today(DateTime.UtcNow);
        TrainingAssignment row;
        int versionId;
        Class? cls = null;
        DateOnly? due;
        if (course.DeliveryMode == DeliveryModes.SelfPaced)
        {
            if (req.ClassId is not null) throw new BusinessException("Khóa Self-paced không đăng ký theo lớp (BR-02).");
            var version = await PublishedVersionAsync(course.CourseId, ct);
            var courseVersionIds = await db.CourseVersions.Where(v => v.CourseId == course.CourseId).Select(v => v.CourseVersionId).ToListAsync(ct);
            row = open.Where(t => t.CourseVersionId is { } v && courseVersionIds.Contains(v)).OrderBy(t => t.TrainingAssignmentId).FirstOrDefault()
                  ?? throw NotOpen();
            versionId = version.CourseVersionId;
            due = LearningRules.SelfDueDate(today, version.DefaultCompletionDays, null);
        }
        else
        {
            if (req.ClassId is not { } classId) throw new BusinessException("Chọn lớp để đăng ký khóa Blended (BR-02).", code: "CLASS_REQUIRED");
            cls = await db.Classes.AsNoTracking().SingleOrDefaultAsync(c => c.ClassId == classId, ct)
                  ?? throw new BusinessException("Không tìm thấy lớp.", StatusCodes.Status404NotFound);
            if (cls.CourseId != course.CourseId) throw new BusinessException("Lớp không thuộc khóa học đã chọn.");
            row = open.Where(t => t.ClassId == classId).OrderBy(t => t.TrainingAssignmentId).FirstOrDefault() ?? throw NotOpen();
            if (!EnrollableClassStatuses.Contains(cls.Status))
                throw new BusinessException($"Lớp {cls.Code} không còn nhận học viên.", StatusCodes.Status409Conflict, "CLASS_NOT_OPEN");
            versionId = cls.CourseVersionId;
            due = LearningRules.SelfDueDate(today, null, cls.EndDate);
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (cls is not null)
        {
            // AD03-A4, NFR-P03: chỉ tăng khi còn chỗ — kiểm tra và giữ chỗ là một câu lệnh, không vượt sức chứa khi đăng ký đồng thời
            var ok = await db.Classes
                .Where(c => c.ClassId == cls.ClassId && EnrollableClassStatuses.Contains(c.Status)
                            && (c.Capacity == null || c.EnrolledCount < c.Capacity))
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.EnrolledCount, c => c.EnrolledCount + 1), ct);
            if (ok == 0)
                throw new BusinessException($"Lớp {cls.Code} đã đủ học viên. Bạn có thể chọn lớp khác.", StatusCodes.Status409Conflict, "CLASS_FULL");
        }
        var e = new Enrollment
        {
            UserId = uid, CourseId = course.CourseId, CourseVersionId = versionId, ClassId = cls?.ClassId,
            Source = EnrollmentSources.Self, // SELF ⇒ TrainingAssignmentId NULL (CHECK, đặc tả CSDL 3.22)
            EnrolledAt = DateTime.UtcNow, DueDate = due,
        };
        db.Enrollments.Add(e);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw AlreadyEnrolled(); // BR-15: bấm hai lần hoặc vừa được giao cùng khóa — giao dịch hoàn tác cả phần giữ chỗ
        }
        audit.Log("ENROLLMENT_SELF", "Enrollment", e.EnrollmentId,
            cls is null ? $"Tự đăng ký {course.Code}" : $"Tự đăng ký {course.Code}, lớp {cls.Code}",
            new { openAssignmentId = row.TrainingAssignmentId, row.BatchId });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new RegisterResult(e.EnrollmentId, course.Code, cls?.Code, due);
    }

    // ───────── hỗ trợ ─────────

    private static BusinessException AlreadyEnrolled() =>
        new("Bạn đang có lượt ghi danh hiệu lực cho khóa này (do tự đăng ký hoặc được giao).", StatusCodes.Status409Conflict, "ALREADY_ENROLLED");

    private static BusinessException NotOpen() =>
        new("Khóa/lớp chưa mở đăng ký cho bạn hoặc đã hết thời gian đăng ký.", StatusCodes.Status403Forbidden, "REGISTRATION_CLOSED");

    private async Task<CourseVersion> PublishedVersionAsync(int courseId, CancellationToken ct) =>
        await db.CourseVersions.AsNoTracking().SingleOrDefaultAsync(v => v.CourseId == courseId && v.Status == VersionStatus.Published, ct)
        ?? throw new BusinessException("Khóa chưa có phiên bản xuất bản.", StatusCodes.Status404NotFound, "VERSION_NOT_PUBLISHED");

    /// <summary>Khóa đang công bố có bản xuất bản, kèm trạng thái mở đăng ký và ghi danh của tôi.</summary>
    private async Task<List<CatalogItem>> ItemsAsync(int? onlyCourseId, CancellationToken ct)
    {
        var uid = scope.UserId;
        var courses = await db.Courses.Where(c => c.Status == CourseStatus.Active && (onlyCourseId == null || c.CourseId == onlyCourseId))
            .Join(db.CourseVersions.Where(v => v.Status == VersionStatus.Published), c => c.CourseId, v => v.CourseId, (c, v) => new
            {
                c.CourseId, c.Code, c.Name, c.CategoryId,
                CategoryName = db.Categories.Where(x => x.CategoryId == c.CategoryId).Select(x => x.Name).First(),
                c.DeliveryMode, c.Description, v.EstimatedHours, v.DefaultCompletionDays,
                ActivityCount = db.LearningActivities.Count(a => a.CourseVersionId == v.CourseVersionId),
            })
            .ToListAsync(ct);
        var courseIds = courses.Select(c => c.CourseId).ToArray();

        var open = await learning.OpenRowsForMeAsync(ct);
        var openVersionIds = open.Where(t => t.CourseVersionId != null).Select(t => t.CourseVersionId!.Value).Distinct().ToArray();
        var openVersionCourse = await db.CourseVersions.Where(v => openVersionIds.Contains(v.CourseVersionId))
            .Select(v => new { v.CourseVersionId, v.CourseId }).ToDictionaryAsync(v => v.CourseVersionId, v => v.CourseId, ct);
        var openClassIds = open.Where(t => t.ClassId != null).Select(t => t.ClassId!.Value).Distinct().ToArray();
        var openClasses = await db.Classes.Where(c => openClassIds.Contains(c.ClassId) && EnrollableClassStatuses.Contains(c.Status))
            .Select(c => new { c.ClassId, c.CourseId }).ToListAsync(ct);

        var mine = await db.Enrollments.Where(e => e.UserId == uid && courseIds.Contains(e.CourseId))
            .Select(e => new
            {
                e.EnrollmentId, e.CourseId, e.Status, e.Result, e.CompletedAt, e.ProgressPercent,
                ClassCode = db.Classes.Where(c => c.ClassId == e.ClassId).Select(c => c.Code).FirstOrDefault(),
            }).ToListAsync(ct);

        return courses.Select(c =>
        {
            var selfRows = open.Where(t => t.CourseVersionId is { } v && openVersionCourse.GetValueOrDefault(v) == c.CourseId).ToList();
            var active = mine.FirstOrDefault(e => e.CourseId == c.CourseId && EnrollmentRules.IsActive(e.Status));
            var passed = mine.Where(e => e.CourseId == c.CourseId && e.Status == EnrollmentStatus.Completed && e.Result == EnrollmentResults.Passed)
                .Max(e => e.CompletedAt);
            return new CatalogItem(c.CourseId, c.Code, c.Name, c.CategoryId, c.CategoryName, c.DeliveryMode, c.Description,
                c.EstimatedHours, c.DefaultCompletionDays, c.ActivityCount,
                c.DeliveryMode == DeliveryModes.SelfPaced && selfRows.Count > 0,
                selfRows.Count > 0 && selfRows.All(t => t.OpenUntil != null) ? selfRows.Max(t => t.OpenUntil) : null,
                openClasses.Count(x => x.CourseId == c.CourseId),
                new MyCourseState(active?.EnrollmentId, active?.Status, active?.ClassCode, active?.ProgressPercent, passed));
        }).ToList();
    }

    /// <summary>Bỏ dấu và chữ hoa để tìm kiếm không dấu trong bộ nhớ.</summary>
    private static string Fold(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var normalized = s.Replace('đ', 'd').Replace('Đ', 'D').Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(normalized.Length);
        foreach (var ch in normalized)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(ch));
        return sb.ToString();
    }
}
