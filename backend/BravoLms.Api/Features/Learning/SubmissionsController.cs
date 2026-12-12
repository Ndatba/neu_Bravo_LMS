using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Learning;

public record SubmissionItem(int SubmissionId, int SubmissionNo, string FileName, DateTime SubmittedAt, bool IsLate, string Status,
    decimal? Score, string? Feedback, DateTime? GradedAt, string? GradedByName);

public record AssignmentOverview(int EnrollmentId, int ActivityId, string Title, string? Instructions, decimal? PassScore, DateOnly? DueDate,
    bool AllowResubmit, decimal? BestScore, bool Passed, string? SubmitBlock, string[] AllowedExtensions, SubmissionItem[] Submissions);

public record GradingRow(int SubmissionId, int EnrollmentId, int UserId, string EmployeeCode, string FullName, string? DepartmentName,
    int CourseId, string CourseCode, string CourseName, int? ClassId, string? ClassCode, int ActivityId, string ActivityTitle,
    int SubmissionNo, string FileName, DateTime SubmittedAt, bool IsLate, string Status, decimal? Score, decimal? PassScore,
    string? Feedback, DateTime? GradedAt);

public record GradingQuery(string? Status, int? CourseId, int? ClassId, string? Keyword, int Page = 1, int PageSize = 20);

public record GradeRequest(decimal Score, string? Feedback);

/// <summary>Học viên nộp bài tập (FR04-12): tệp theo loại cấu hình chung (PL-06), số lần nộp, nộp lại khi được phép, nộp muộn là cờ tính toán.</summary>
[ApiController]
[Route("api/learn")]
[Authorize(Roles = RoleCodes.Employee)]
public class SubmissionsController(AppDbContext db, LearningService learning, FileStorage storage, Notifier notifier) : ControllerBase
{
    [HttpGet("{enrollmentId:int}/activities/{activityId:int}/submissions")]
    public async Task<AssignmentOverview> Overview(int enrollmentId, int activityId, CancellationToken ct)
    {
        var s = await learning.LoadAsync(enrollmentId, ct);
        return await OverviewOf(s, AssignmentActivity(s, activityId), ct);
    }

    [HttpPost("{enrollmentId:int}/activities/{activityId:int}/submissions")]
    [RequestSizeLimit(600L * 1024 * 1024)]
    public async Task<AssignmentOverview> Submit(int enrollmentId, int activityId, IFormFile file, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await learning.LockAsync(enrollmentId, ct);
        var s = await learning.LoadAsync(enrollmentId, ct);
        var a = AssignmentActivity(s, activityId);
        learning.ActivityFor(s, activityId, forWrite: true);
        var previous = await db.AssignmentSubmissions.Where(x => x.EnrollmentId == enrollmentId && x.ActivityId == activityId)
            .Select(x => x.SubmissionNo).ToListAsync(ct);
        if (AssessmentRules.SubmitBlock(previous.Count, a.AllowResubmit) is { } block)
            throw new BusinessException(block, StatusCodes.Status409Conflict, "RESUBMIT_NOT_ALLOWED");

        var stored = await storage.SaveAsync(file, $"submissions/{enrollmentId}/{activityId}", null, ct);
        db.AssignmentSubmissions.Add(new AssignmentSubmission
        {
            EnrollmentId = enrollmentId, ActivityId = activityId, CourseVersionId = s.Enrollment.CourseVersionId,
            SubmissionNo = previous.Count == 0 ? 1 : previous.Max() + 1, FilePath = stored.RelativePath, FileName = stored.FileName,
            SubmittedAt = Clock.UtcNowSeconds(),
        });
        var p = learning.ProgressFor(s, a);
        p.LastAccessAt = now;
        if (p.Status == ProgressStatus.NotStarted) p.Status = ProgressStatus.InProgress;
        await learning.RecomputeAsync(s, now, started: true, ct);

        var e = s.Enrollment;
        var graders = await db.InstructorAssignments
            .Where(x => x.CourseId == e.CourseId || (e.ClassId != null && x.ClassId == e.ClassId)).Select(x => x.UserId).ToListAsync(ct);
        notifier.Send(graders, NotificationTypes.Grade, $"Có bài nộp mới cần chấm: {a.Title}", null, NotificationRefs.Enrollment, e.EnrollmentId);
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            storage.Delete(stored.RelativePath);
            throw new BusinessException("Bài vừa được nộp từ nơi khác; tải lại trang để xem.", StatusCodes.Status409Conflict, "RESUBMIT_NOT_ALLOWED");
        }
        return await OverviewOf(s, a, ct);
    }

    [HttpGet("submissions/{submissionId:int}/file")]
    public async Task<IActionResult> File(int submissionId, CancellationToken ct)
    {
        var sub = await db.AssignmentSubmissions.AsNoTracking().SingleOrDefaultAsync(x => x.SubmissionId == submissionId, ct)
                  ?? throw new BusinessException("Không tìm thấy bài nộp.", StatusCodes.Status404NotFound);
        await learning.LoadAsync(sub.EnrollmentId, ct); // chỉ chủ ghi danh
        return SubmissionFiles.Serve(this, storage, sub);
    }

    private static LearningActivity AssignmentActivity(LearningState s, int activityId)
    {
        var a = s.Activities.SingleOrDefault(x => x.ActivityId == activityId)
                ?? throw new BusinessException("Hoạt động không thuộc phiên bản bạn đã ghi danh.", StatusCodes.Status404NotFound);
        if (a.ActivityType != ActivityTypes.Assignment) throw new BusinessException("Hoạt động không phải bài tập.", StatusCodes.Status400BadRequest);
        return a;
    }

    private async Task<AssignmentOverview> OverviewOf(LearningState s, LearningActivity a, CancellationToken ct)
    {
        var e = s.Enrollment;
        var due = await SubmissionFiles.DueAsync(db, e, a.DueOffsetDays, ct);
        var subs = await db.AssignmentSubmissions.Where(x => x.EnrollmentId == e.EnrollmentId && x.ActivityId == a.ActivityId)
            .OrderByDescending(x => x.SubmissionNo)
            .Select(x => new { x, Grader = x.GradedBy == null ? null : db.Users.Where(u => u.UserId == x.GradedBy).Select(u => u.FullName).FirstOrDefault() })
            .ToListAsync(ct);
        var best = s.Progress.GetValueOrDefault(a.ActivityId)?.BestScore;
        var block = s.LockReason(a.ActivityId)
                    ?? (LearningService.CanRecord(e.Status) ? null : "Lượt ghi danh đã được chốt, chỉ xem lại được bài nộp.")
                    ?? AssessmentRules.SubmitBlock(subs.Count, a.AllowResubmit);
        return new AssignmentOverview(e.EnrollmentId, a.ActivityId, a.Title, a.Instructions, a.PassScore, due, a.AllowResubmit, best,
            AssessmentRules.Passed(best, a.PassScore), block, storage.AllowedExtensions,
            subs.Select(r => new SubmissionItem(r.x.SubmissionId, r.x.SubmissionNo, r.x.FileName, r.x.SubmittedAt,
                AssessmentRules.IsLate(ClassRules.Today(r.x.SubmittedAt), due), r.x.Status, r.x.Score, r.x.Feedback, r.x.GradedAt, r.Grader)).ToArray());
    }
}

internal static class SubmissionFiles
{
    public static IActionResult Serve(ControllerBase c, FileStorage storage, AssignmentSubmission sub)
    {
        if (!storage.Exists(sub.FilePath)) throw new BusinessException("Tệp bài nộp không còn trên máy chủ.", StatusCodes.Status404NotFound);
        var r = c.PhysicalFile(storage.Resolve(sub.FilePath), FileStorage.ContentType(sub.FilePath), enableRangeProcessing: true);
        if (!sub.FilePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) r.FileDownloadName = sub.FileName;
        return r;
    }

    /// <summary>Hạn nộp: ngày bắt đầu lớp (Blended) hoặc ngày ghi danh (Self-paced) + DueOffsetDays.</summary>
    public static async Task<DateOnly?> DueAsync(AppDbContext db, Enrollment e, int? dueOffsetDays, CancellationToken ct)
    {
        if (dueOffsetDays is null) return null;
        DateOnly? classStart = e.ClassId is { } cid ? await db.Classes.Where(c => c.ClassId == cid).Select(c => c.StartDate).SingleAsync(ct) : null;
        return AssessmentRules.AssignmentDue(dueOffsetDays, classStart, ClassRules.Today(e.EnrolledAt));
    }
}

/// <summary>
/// Chấm bài tập (FR04-13): GV chỉ thấy/chấm bài thuộc khóa mình phụ trách nội dung hoặc lớp mình dạy; QLĐT thấy tất cả.
/// Điểm 0–100 (PL-04); chấm lại ghi AuditLogs <c>SUBMISSION_REGRADE</c>; đạt điểm yêu cầu thì hoạt động hoàn thành.
/// </summary>
[ApiController]
[Route("api/grading")]
[Authorize(Roles = RoleCodes.Instructor + "," + RoleCodes.TrainingManager)]
public class GradingController(AppDbContext db, LearningService learning, ScopeService scope, AuditService audit, Notifier notifier,
    FileStorage storage) : ControllerBase
{
    [HttpGet("submissions")]
    public async Task<PagedResult<GradingRow>> List([FromQuery] GradingQuery f, CancellationToken ct)
    {
        var q = Scoped();
        if (!string.IsNullOrWhiteSpace(f.Status)) q = q.Where(x => x.Status == f.Status);
        if (f.CourseId is { } courseId) q = q.Where(x => db.Enrollments.Any(e => e.EnrollmentId == x.EnrollmentId && e.CourseId == courseId));
        if (f.ClassId is { } classId) q = q.Where(x => db.Enrollments.Any(e => e.EnrollmentId == x.EnrollmentId && e.ClassId == classId));
        if (!string.IsNullOrWhiteSpace(f.Keyword))
        {
            var kw = f.Keyword.Trim();
            q = q.Where(x => db.Enrollments.Any(e => e.EnrollmentId == x.EnrollmentId
                && db.Users.Any(u => u.UserId == e.UserId && (u.FullName.Contains(kw) || u.EmployeeCode.Contains(kw)))));
        }
        var total = await q.CountAsync(ct);
        var page = Math.Max(1, f.Page);
        var size = Math.Clamp(f.PageSize, 1, 100);
        var items = await Project(q.OrderBy(x => x.Status == SubmissionStatus.Submitted ? 0 : 1).ThenBy(x => x.SubmittedAt)
            .Skip((page - 1) * size).Take(size), ct);
        return new PagedResult<GradingRow>(items, total, page, size);
    }

    [HttpGet("submissions/{submissionId:int}/file")]
    public async Task<IActionResult> File(int submissionId, CancellationToken ct) =>
        SubmissionFiles.Serve(this, storage, await InScopeAsync(submissionId, ct));

    [HttpPut("submissions/{submissionId:int}/grade")]
    public async Task<GradingRow> Grade(int submissionId, GradeRequest req, CancellationToken ct)
    {
        if (req.Score is < 0 or > 100) throw new BusinessException("Điểm phải trong thang 0–100.", StatusCodes.Status400BadRequest, "SCORE_OUT_OF_RANGE");
        var feedback = string.IsNullOrWhiteSpace(req.Feedback) ? null : req.Feedback.Trim();
        if (feedback?.Length > 2000) throw new BusinessException("Nhận xét tối đa 2000 ký tự.", StatusCodes.Status400BadRequest);
        var sub = await InScopeAsync(submissionId, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await learning.LockAsync(sub.EnrollmentId, ct);
        sub = await InScopeAsync(submissionId, ct); // đọc lại sau khi khóa: hai người có thể chấm cùng lúc
        var e = await db.Enrollments.SingleAsync(x => x.EnrollmentId == sub.EnrollmentId, ct);
        if (e.Status is EnrollmentStatus.Withdrawn or EnrollmentStatus.Cancelled)
            throw new BusinessException("Lượt ghi danh đã bị rút hoặc hủy, không chấm được.", StatusCodes.Status409Conflict, "ENROLLMENT_INACTIVE");

        var now = DateTime.UtcNow;
        var score = Math.Round(req.Score, 2);
        if (sub.Status == SubmissionStatus.Graded)
            audit.Log("SUBMISSION_REGRADE", "AssignmentSubmission", sub.SubmissionId, feedback,
                new { oldScore = sub.Score, newScore = score, oldFeedback = sub.Feedback });
        else
            audit.Log("SUBMISSION_GRADE", "AssignmentSubmission", sub.SubmissionId, null, new { score });
        sub.Status = SubmissionStatus.Graded;
        sub.Score = score;
        sub.Feedback = feedback;
        sub.GradedBy = scope.UserId;
        sub.GradedAt = Clock.UtcNowSeconds();

        if (LearningService.CanRecord(e.Status))
        {
            var s = await learning.StateOfAsync(e, ct);
            var a = s.Activities.Single(x => x.ActivityId == sub.ActivityId);
            var p = learning.ProgressFor(s, a);
            var others = await db.AssignmentSubmissions
                .Where(x => x.EnrollmentId == e.EnrollmentId && x.ActivityId == a.ActivityId && x.SubmissionId != sub.SubmissionId && x.Score != null)
                .Select(x => x.Score).ToListAsync(ct);
            p.BestScore = others.Append(score).Max();
            if (p.Status == ProgressStatus.NotStarted) p.Status = ProgressStatus.InProgress;
            if (AssessmentRules.AssignmentCompleted(others.Append(score), a.PassScore)) LearningService.Complete(p, now);
            await learning.RecomputeAsync(s, now, started: true, ct);
            var title = a.Title;
            notifier.Send([e.UserId], NotificationTypes.Grade, $"Bài tập \"{title}\" đã được chấm: {score:0.##} điểm", feedback,
                NotificationRefs.Enrollment, e.EnrollmentId);
        }
        await learning.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return (await Project(db.AssignmentSubmissions.Where(x => x.SubmissionId == submissionId), ct)).Single();
    }

    private async Task<List<GradingRow>> Project(IQueryable<AssignmentSubmission> q, CancellationToken ct)
    {
        var rows = await q
            .Join(db.Enrollments, x => x.EnrollmentId, e => e.EnrollmentId, (x, e) => new { x, e })
            .Join(db.Users, r => r.e.UserId, u => u.UserId, (r, u) => new { r.x, r.e, u })
            .Join(db.Courses, r => r.e.CourseId, c => c.CourseId, (r, c) => new { r.x, r.e, r.u, c })
            .Join(db.LearningActivities, r => r.x.ActivityId, a => a.ActivityId, (r, a) => new
            {
                r.x, r.e, CourseId = r.c.CourseId, CourseCode = r.c.Code, CourseName = r.c.Name, a.Title, a.PassScore, a.DueOffsetDays,
                r.u.EmployeeCode, r.u.FullName,
                Dept = db.Departments.Where(d => d.DepartmentId == r.u.DepartmentId).Select(d => d.Name).FirstOrDefault(),
                ClassCode = db.Classes.Where(k => k.ClassId == r.e.ClassId).Select(k => k.Code).FirstOrDefault(),
                ClassStart = db.Classes.Where(k => k.ClassId == r.e.ClassId).Select(k => (DateOnly?)k.StartDate).FirstOrDefault(),
            })
            .ToListAsync(ct);
        return rows.Select(r =>
        {
            var due = AssessmentRules.AssignmentDue(r.DueOffsetDays, r.ClassStart, ClassRules.Today(r.e.EnrolledAt));
            return new GradingRow(r.x.SubmissionId, r.e.EnrollmentId, r.e.UserId, r.EmployeeCode, r.FullName, r.Dept, r.CourseId, r.CourseCode,
                r.CourseName, r.e.ClassId, r.ClassCode, r.x.ActivityId, r.Title, r.x.SubmissionNo, r.x.FileName, r.x.SubmittedAt,
                AssessmentRules.IsLate(ClassRules.Today(r.x.SubmittedAt), due), r.x.Status, r.x.Score, r.PassScore, r.x.Feedback, r.x.GradedAt);
        }).ToList();
    }

    /// <summary>Bài nộp trong phạm vi: QLĐT tất cả; GV khi phụ trách nội dung khóa hoặc được phân công lớp của ghi danh.</summary>
    private IQueryable<AssignmentSubmission> Scoped()
    {
        if (scope.IsTrainingManager) return db.AssignmentSubmissions;
        var uid = scope.UserId;
        return db.AssignmentSubmissions.Where(x => db.Enrollments.Any(e => e.EnrollmentId == x.EnrollmentId
            && db.InstructorAssignments.Any(i => i.UserId == uid && (i.CourseId == e.CourseId || (e.ClassId != null && i.ClassId == e.ClassId)))));
    }

    private async Task<AssignmentSubmission> InScopeAsync(int submissionId, CancellationToken ct)
    {
        var sub = await db.AssignmentSubmissions.SingleOrDefaultAsync(x => x.SubmissionId == submissionId, ct)
                  ?? throw new BusinessException("Không tìm thấy bài nộp.", StatusCodes.Status404NotFound);
        if (!await Scoped().AnyAsync(x => x.SubmissionId == submissionId, ct)) throw ScopeService.Forbidden();
        return sub;
    }
}
