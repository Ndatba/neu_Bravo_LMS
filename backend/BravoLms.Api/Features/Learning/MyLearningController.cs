using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Learning;

public record MyCoursesFilter(string? Status = null, string? Mode = null, string? Source = null, string? Q = null);

public record MyCourseItem(
    int EnrollmentId, int CourseId, string CourseCode, string CourseName, string DeliveryMode, int VersionNo,
    int? ClassId, string? ClassCode, string Source, string SourceLabel, string Status, decimal ProgressPercent,
    DateTime EnrolledAt, DateTime? StartedAt, DateOnly? DueDate, bool IsOverdue, string? Result, DateTime? CompletedAt,
    DateTime? LastAccessAt, int CategoryId, string CategoryName, int RequiredCount, int CompletedRequiredCount, NextActivity? Next,
    string? LockReason);

/// <summary>Bài học kế tiếp của ghi danh đang học (cùng quy tắc với nút "Học tiếp" ở trang học).</summary>
public record NextActivity(int ActivityId, string Title, string ActivityType);

public record TaskPathCourse(
    int CourseId, string Code, string Name, string DeliveryMode, int SortOrder, bool IsRequired, bool AcceptPriorResult,
    string? PrerequisiteCode, bool IsPassed, bool IsRecognizedFromOther, DateTime? PassedAt,
    int? CurrentEnrollmentId, string? CurrentStatus, decimal? CurrentProgress, string? ClassCode, string? Waiting, bool IsLocked);

public record TaskPath(
    int TrainingAssignmentId, int LearningPathId, string Code, string Name, DateTime AssignedAt, DateOnly? DueDate, bool IsOverdue,
    int RequiredCount, int PassedRequiredCount, decimal Percent, bool IsCompleted, TaskPathCourse[] Courses);

public record TaskItem(
    int TrainingAssignmentId, string ContentType, int CourseId, string Code, string Name, string DeliveryMode, string? ClassCode,
    DateTime AssignedAt, DateOnly? DueDate, int? EnrollmentId, string? EnrollmentStatus, decimal? ProgressPercent,
    string? Result, bool IsOverdue);

public record UpcomingSession(
    int SessionId, int ClassId, string ClassCode, string CourseName, string ActivityTitle, DateTime StartTime, DateTime EndTime,
    string? Location, string? MeetingUrl, string? Preparation, int EnrollmentId);

public record MyTasks(TaskPath[] Paths, TaskItem[] Items, UpcomingSession[] Sessions);

/// <summary>Dòng của view <c>vw_PathProgress</c> (BR-16) cho một nhân viên.</summary>
public class PathProgressRow
{
    public int TrainingAssignmentId { get; set; }
    public int LearningPathId { get; set; }
    public DateTime AssignedAt { get; set; }
    public DateOnly? PathDueDate { get; set; }
    public int CourseId { get; set; }
    public bool IsRequired { get; set; }
    public int SortOrder { get; set; }
    public bool AcceptPriorResult { get; set; }
    public int? RecognizedEnrollmentId { get; set; }
    public DateTime? RecognizedCompletedAt { get; set; }
    public bool IsPassed { get; set; }
    public bool IsRecognizedFromOther { get; set; }
    public int? CurrentEnrollmentId { get; set; }
    public bool IsOverdue { get; set; }
}

/// <summary>
/// Không gian học tập cá nhân (FR04-01, FR04-07) và nhiệm vụ được giao (FR03-12). Chỉ dữ liệu của người đang đăng nhập.
/// </summary>
[ApiController]
[Route("api/my")]
[Authorize(Roles = RoleCodes.Employee)]
public class MyLearningController(AppDbContext db, ScopeService scope, LearningService learning) : ControllerBase
{
    /// <summary>Khóa đào tạo của tôi. <c>Status</c>: ACTIVE (đang học), DONE (đã hoàn thành/chốt), ENDED (rút/hủy) hoặc trống = tất cả.</summary>
    [HttpGet("courses")]
    public async Task<List<MyCourseItem>> Courses([FromQuery] MyCoursesFilter f, CancellationToken ct)
    {
        var uid = scope.UserId;
        var today = ClassRules.Today(DateTime.UtcNow);
        var query = db.Enrollments.Where(e => e.UserId == uid);
        query = f.Status switch
        {
            "ACTIVE" => query.Where(e => e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress),
            "DONE" => query.Where(e => e.Status == EnrollmentStatus.Completed || e.Status == EnrollmentStatus.Closed),
            "ENDED" => query.Where(e => e.Status == EnrollmentStatus.Withdrawn || e.Status == EnrollmentStatus.Cancelled),
            _ => query,
        };
        if (!string.IsNullOrWhiteSpace(f.Source)) query = query.Where(e => e.Source == f.Source);
        if (!string.IsNullOrWhiteSpace(f.Mode)) query = query.Where(e => db.Courses.Any(c => c.CourseId == e.CourseId && c.DeliveryMode == f.Mode));
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var kw = f.Q.Trim();
            query = query.Where(e => db.Courses.Any(c => c.CourseId == e.CourseId && (c.Code.Contains(kw) || c.Name.Contains(kw))));
        }
        var rows = await query
            .OrderBy(e => e.Status == EnrollmentStatus.InProgress ? 0 : e.Status == EnrollmentStatus.NotStarted ? 1 : 2)
            .ThenByDescending(e => e.EnrolledAt)
            .Select(e => new
            {
                e.EnrollmentId, e.CourseId, e.CourseVersionId,
                Course = db.Courses.Where(c => c.CourseId == e.CourseId).Select(c => new { c.Code, c.Name, c.DeliveryMode, c.CategoryId, CategoryName = db.Categories.Where(k => k.CategoryId == c.CategoryId).Select(k => k.Name).First() }).First(),
                VersionNo = db.CourseVersions.Where(v => v.CourseVersionId == e.CourseVersionId).Select(v => v.VersionNo).First(),
                e.ClassId, ClassCode = db.Classes.Where(c => c.ClassId == e.ClassId).Select(c => c.Code).FirstOrDefault(),
                e.Source,
                PathCode = db.TrainingAssignments.Where(t => t.TrainingAssignmentId == e.TrainingAssignmentId)
                    .Select(t => db.LearningPaths.Where(p => p.LearningPathId == t.LearningPathId).Select(p => p.Code).FirstOrDefault())
                    .FirstOrDefault(),
                e.Status, e.ProgressPercent, e.EnrolledAt, e.StartedAt, e.DueDate, e.Result, e.CompletedAt,
                LastAccessAt = db.ActivityProgress.Where(p => p.EnrollmentId == e.EnrollmentId).Max(p => p.LastAccessAt),
            })
            .ToListAsync(ct);

        // Bài kế tiếp và số bài bắt buộc đã xong
        var ids = rows.Select(r => r.EnrollmentId).ToArray();
        var versionIds = rows.Select(r => r.CourseVersionId).Distinct().ToArray();
        var activities = (await db.LearningActivities.Where(a => versionIds.Contains(a.CourseVersionId))
            .Join(db.Modules, a => a.ModuleId, m => m.ModuleId, (a, m) => new { a, ModuleOrder = m.SortOrder })
            .OrderBy(x => x.ModuleOrder).ThenBy(x => x.a.SortOrder)
            .Select(x => new { x.a.CourseVersionId, x.a.ActivityId, x.a.ActivityType, x.a.IsRequired, x.a.PrerequisiteActivityId, x.a.Title, x.a.MaxAttempts, x.a.PassScore })
            .ToListAsync(ct)).ToLookup(a => a.CourseVersionId);
        var attempts = (await db.QuizAttempts.Where(x => ids.Contains(x.EnrollmentId)).GroupBy(x => new { x.EnrollmentId, x.ActivityId })
            .Select(g => new { g.Key.EnrollmentId, g.Key.ActivityId, Used = g.Count(), Open = g.Count(x => x.Status == AttemptStatus.InProgress) })
            .ToListAsync(ct)).ToDictionary(x => (x.EnrollmentId, x.ActivityId));
        var locks = rows.Any(r => LearningService.IsPathLocked(r.Status)) ? await learning.PathLocksAsync(uid, ct) : [];
        var progress = (await db.ActivityProgress.Where(p => ids.Contains(p.EnrollmentId))
            .Select(p => new { p.EnrollmentId, p.ActivityId, p.Status, p.LastAccessAt, p.BestScore }).ToListAsync(ct)).ToLookup(p => p.EnrollmentId);

        return rows.Select(r =>
        {
            var own = activities[r.CourseVersionId].ToList();
            var facts = own.Select(a => new ActivityFacts(a.ActivityId, a.ActivityType, a.IsRequired, a.PrerequisiteActivityId, a.Title)).ToList();
            var completed = progress[r.EnrollmentId].Where(p => p.Status == ProgressStatus.Completed).Select(p => p.ActivityId).ToHashSet();
            // Hết lượt kiểm tra mà chưa đạt: điểm cao nhất là kết quả cuối, không gợi ý quay lại bài đó (cùng quy tắc trang học)
            var settled = own.Where(a => attempts.TryGetValue((r.EnrollmentId, a.ActivityId), out var t) && AssessmentRules.Exhausted(t.Used, a.MaxAttempts,
                    t.Open > 0, progress[r.EnrollmentId].FirstOrDefault(p => p.ActivityId == a.ActivityId)?.BestScore, a.PassScore))
                .Select(a => a.ActivityId).Concat(completed).ToHashSet();
            var locked = LearningService.IsPathLocked(r.Status) ? locks.GetValueOrDefault(r.CourseId) : null;
            var next = EnrollmentRules.IsActive(r.Status) && locked is null
                ? LearningRules.NextActivity(facts, settled, progress[r.EnrollmentId].Where(p => p.LastAccessAt != null).ToDictionary(p => p.ActivityId, p => p.LastAccessAt!.Value))
                : null;
            var nextFacts = facts.FirstOrDefault(a => a.ActivityId == next);
            return new MyCourseItem(r.EnrollmentId, r.CourseId, r.Course.Code, r.Course.Name, r.Course.DeliveryMode, r.VersionNo,
            r.ClassId, r.ClassCode, r.Source,
            r.Source == EnrollmentSources.Self ? "Tự đăng ký" : r.PathCode is { } code ? $"Chương trình {code}" : "Được giao",
            r.Status, r.ProgressPercent, r.EnrolledAt, r.StartedAt, r.DueDate,
            EnrollmentRules.IsActive(r.Status) && r.DueDate is { } d && d < today, r.Result, r.CompletedAt, r.LastAccessAt,
                r.Course.CategoryId, r.Course.CategoryName, facts.Count(a => a.IsRequired), facts.Count(a => a.IsRequired && completed.Contains(a.ActivityId)),
                nextFacts is null ? null : new NextActivity(nextFacts.ActivityId, nextFacts.Title!, nextFacts.ActivityType), locked);
        }).ToList();
    }

    /// <summary>
    /// Nhiệm vụ: chương trình được giao với tiến độ theo khóa (BR-16 — khóa đã Đạt ở ghi danh khác vẫn được công nhận nếu
    /// chương trình cho phép), khóa/lớp được giao riêng, và các buổi học sắp tới của lớp đang học.
    /// </summary>
    [HttpGet("tasks")]
    public async Task<MyTasks> Tasks(CancellationToken ct)
    {
        var uid = scope.UserId;
        var now = DateTime.UtcNow;
        var today = ClassRules.Today(now);

        // ── chương trình ──
        var progress = await db.Database
            .SqlQuery<PathProgressRow>($"""
                SELECT TrainingAssignmentId, LearningPathId, AssignedAt, PathDueDate, CourseId, IsRequired, SortOrder, AcceptPriorResult,
                       RecognizedEnrollmentId, RecognizedCompletedAt, IsPassed, IsRecognizedFromOther, CurrentEnrollmentId, IsOverdue
                FROM dbo.vw_PathProgress WHERE UserId = {uid}
                """)
            .ToListAsync(ct);
        var pathIds = progress.Select(p => p.LearningPathId).Distinct().ToArray();
        var paths = await db.LearningPaths.Where(p => pathIds.Contains(p.LearningPathId)).ToDictionaryAsync(p => p.LearningPathId, ct);
        var pathCourses = await db.LearningPathCourses.Where(x => pathIds.Contains(x.LearningPathId)).ToListAsync(ct);

        var enrollments = await db.Enrollments.Where(e => e.UserId == uid)
            .Select(e => new
            {
                e.EnrollmentId, e.CourseId, e.TrainingAssignmentId, e.Status, e.ProgressPercent, e.Result, e.CompletedAt, e.DueDate,
                ClassCode = db.Classes.Where(c => c.ClassId == e.ClassId).Select(c => c.Code).FirstOrDefault(),
            }).ToListAsync(ct);
        var courseIds = progress.Select(p => p.CourseId).Concat(enrollments.Select(e => e.CourseId)).Distinct().ToArray();
        var courses = await db.Courses.Where(c => courseIds.Contains(c.CourseId))
            .Select(c => new { c.CourseId, c.Code, c.Name, c.DeliveryMode }).ToDictionaryAsync(c => c.CourseId, ct);

        var locks = await learning.PathLocksAsync(uid, ct);
        var taskPaths = progress.GroupBy(p => p.TrainingAssignmentId).Select(g =>
        {
            var first = g.First();
            var path = paths[first.LearningPathId];
            var items = g.OrderBy(p => p.SortOrder).Select(p =>
            {
                var c = courses[p.CourseId];
                var cur = p.CurrentEnrollmentId is { } ce ? enrollments.FirstOrDefault(e => e.EnrollmentId == ce) : null;
                var pre = pathCourses.First(x => x.LearningPathId == first.LearningPathId && x.CourseId == p.CourseId).PrerequisiteCourseId;
                var locked = !p.IsPassed && cur is not null && LearningService.IsPathLocked(cur.Status) ? locks.GetValueOrDefault(p.CourseId) : null;
                string? waiting = null;
                if (!p.IsPassed && cur is null)
                    waiting = c.DeliveryMode == DeliveryModes.Blended ? "Chưa có lớp — chờ QLĐT xếp lớp hoặc tự đăng ký lớp đang mở"
                                                                      : "Chưa có ghi danh — liên hệ QLĐT";
                else waiting = locked;
                return new TaskPathCourse(p.CourseId, c.Code, c.Name, c.DeliveryMode, p.SortOrder, p.IsRequired, p.AcceptPriorResult,
                    pre is { } pid && courses.TryGetValue(pid, out var pc) ? pc.Code : null,
                    p.IsPassed, p.IsRecognizedFromOther, p.RecognizedCompletedAt,
                    cur?.EnrollmentId, cur?.Status, cur?.ProgressPercent, cur?.ClassCode, waiting, locked is not null);
            }).ToArray();
            var required = items.Count(i => i.IsRequired);
            var passed = items.Count(i => i.IsRequired && i.IsPassed);
            var percent = required == 0 ? 0 : Math.Round(passed * 100m / required, 1);
            return new TaskPath(first.TrainingAssignmentId, path.LearningPathId, path.Code, path.Name, first.AssignedAt, first.PathDueDate,
                g.Any(p => p.IsRequired && p.IsOverdue), required, passed, percent, required > 0 && passed == required, items);
        }).OrderBy(p => p.IsCompleted).ThenBy(p => p.DueDate ?? DateOnly.MaxValue).ToArray();

        // ── khóa/lớp được giao riêng ──
        var rows = await db.TrainingAssignments
            .Where(t => t.Mode == AssignmentModes.Assign && t.Status == AssignmentStatus.Active && t.TargetType == TargetTypes.User
                        && t.TargetId == uid && t.LearningPathId == null)
            .Select(t => new
            {
                t.TrainingAssignmentId, t.ClassId, t.DueDate, t.CreatedAt,
                CourseId = t.ClassId != null
                    ? db.Classes.Where(c => c.ClassId == t.ClassId).Select(c => c.CourseId).First()
                    : db.CourseVersions.Where(v => v.CourseVersionId == t.CourseVersionId).Select(v => v.CourseId).First(),
                ClassCode = db.Classes.Where(c => c.ClassId == t.ClassId).Select(c => c.Code).FirstOrDefault(),
            })
            .OrderByDescending(t => t.CreatedAt).ToListAsync(ct);
        var missing = rows.Select(r => r.CourseId).Where(id => !courses.ContainsKey(id)).Distinct().ToArray();
        foreach (var c in await db.Courses.Where(c => missing.Contains(c.CourseId)).Select(c => new { c.CourseId, c.Code, c.Name, c.DeliveryMode }).ToListAsync(ct))
            courses[c.CourseId] = c;
        var items2 = rows.Select(r =>
        {
            // Ghi danh do dòng này tạo; nếu không (T2/T3) thì ghi danh đang hiệu lực hoặc lần Đạt gần nhất cùng khóa
            var e = enrollments.FirstOrDefault(x => x.TrainingAssignmentId == r.TrainingAssignmentId && !LearningService.BlockedStatuses.Contains(x.Status))
                    ?? enrollments.FirstOrDefault(x => x.CourseId == r.CourseId && EnrollmentRules.IsActive(x.Status))
                    ?? enrollments.Where(x => x.CourseId == r.CourseId && x.Result == EnrollmentResults.Passed).MaxBy(x => x.CompletedAt);
            var c = courses[r.CourseId];
            var due = e?.DueDate ?? r.DueDate;
            return new TaskItem(r.TrainingAssignmentId, r.ClassId is null ? "COURSE" : "CLASS", r.CourseId, c.Code, c.Name, c.DeliveryMode,
                r.ClassCode, r.CreatedAt, due, e?.EnrollmentId, e?.Status, e?.ProgressPercent, e?.Result,
                (e is null || EnrollmentRules.IsActive(e.Status)) && due is { } d && d < today);
        }).ToArray();

        // ── buổi học sắp tới (30 ngày) của lớp đang học ──
        var horizon = now.AddDays(30);
        var sessions = await db.Enrollments
            .Where(e => e.UserId == uid && e.ClassId != null && (e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress))
            .Join(db.ClassSessions, e => e.ClassId, s => s.ClassId, (e, s) => new { e, s })
            .Where(x => x.s.Status == SessionStatus.Planned && x.s.EndTime >= now && x.s.StartTime <= horizon)
            .OrderBy(x => x.s.StartTime)
            .Select(x => new UpcomingSession(x.s.SessionId, x.s.ClassId,
                db.Classes.Where(c => c.ClassId == x.s.ClassId).Select(c => c.Code).First(),
                db.Courses.Where(c => c.CourseId == x.e.CourseId).Select(c => c.Name).First(),
                db.LearningActivities.Where(a => a.ActivityId == x.s.ActivityId).Select(a => a.Title).First(),
                x.s.StartTime, x.s.EndTime, x.s.Location, x.s.MeetingUrl, x.s.Preparation, x.e.EnrollmentId))
            .Take(20).ToArrayAsync(ct);

        return new MyTasks(taskPaths, items2, sessions);
    }
}
