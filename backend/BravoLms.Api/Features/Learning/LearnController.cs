using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Learning;

public record LearnEnrollment(
    int EnrollmentId, int CourseId, string CourseCode, string CourseName, string DeliveryMode, int VersionNo,
    int? ClassId, string? ClassCode, string? ClassName, string Source, string Status, decimal ProgressPercent, DateOnly? DueDate,
    bool IsOverdue, string? Result, DateTime? CompletedAt, int RequiredCount, int CompletedRequiredCount, bool CanRecord,
    DateTime EnrolledAt, decimal? FinalScore, DateTime? FinalizedAt, string? Description, string? Objectives, string? TargetAudience,
    decimal? EstimatedHours, DateOnly? ClassStart, DateOnly? ClassEnd);

public record LearnProgress(
    string Status, int? WatchedSeconds, decimal WatchPercent, int? LastPositionSec, DateTime? ReadConfirmedAt, decimal? BestScore,
    DateTime? LastAccessAt, DateTime? CompletedAt);

public record LearnSession(int SessionId, DateTime StartTime, DateTime EndTime, string? Location, string? MeetingUrl, string? Preparation, string Status,
    string? AttendanceStatus, string InstructorName);

/// <summary>Tình trạng bài kiểm tra, bài tập: hạn nộp (chỉ bài tập), số lần làm/nộp, lần gần nhất, bài nộp mới nhất còn chờ chấm.</summary>
public record LearnAssessment(DateOnly? DueDate, int Count, DateTime? LastAt, bool IsWaiting);

public record LearnActivity(
    int ActivityId, int ModuleId, string Title, string? Description, string ActivityType, bool IsRequired, int? EstimatedMinutes,
    int? PrerequisiteActivityId, string? LockReason, LearnProgress Progress,
    bool HasFile, string? FileName, int? VideoDurationSec, byte? MinWatchPercent, bool RequireReadConfirm,
    decimal? PassScore, int? TimeLimitMinutes, int? MaxAttempts, string? Instructions, int? DueOffsetDays, bool RequireAttendance,
    LearnSession[] Sessions, LearnAssessment? Assessment);

public record LearnModule(int ModuleId, string Title, LearnActivity[] Activities);

public record LearnView(LearnEnrollment Enrollment, LearnModule[] Modules, int? ResumeActivityId);

/// <summary>Đoạn video đã phát liên tục <c>[From, To]</c> (giây) và vị trí hiện tại để tiếp tục.</summary>
public record HeartbeatRequest(double From, double To, double Position);

public record ActivityState(int ActivityId, LearnProgress Progress, bool ActivityCompleted, string EnrollmentStatus, decimal EnrollmentProgress,
    bool CourseCompleted);

/// <summary>
/// Trang học (AD04, FR04-02 → FR04-05): nội dung đúng phiên bản đã ghi danh, khóa/mở theo tiên quyết, ghi nhận xem video
/// có chặn tua, vị trí tiếp tục, xác nhận đọc. Tiến độ lưu theo từng hoạt động của lượt ghi danh.
/// </summary>
[ApiController]
[Route("api/learn")]
[Authorize(Roles = RoleCodes.Employee)]
public class LearnController(AppDbContext db, LearningService learning) : ControllerBase
{
    [HttpGet("{enrollmentId:int}")]
    public async Task<LearnView> View(int enrollmentId, CancellationToken ct)
    {
        var s = await learning.LoadAsync(enrollmentId, ct);
        var e = s.Enrollment;
        var head = await db.Courses.Where(c => c.CourseId == e.CourseId).Select(c => new { c.Code, c.Name, c.DeliveryMode, c.Description, c.Objectives, c.TargetAudience }).SingleAsync(ct);
        var version = await db.CourseVersions.Where(v => v.CourseVersionId == e.CourseVersionId).Select(v => new { v.VersionNo, v.EstimatedHours }).SingleAsync(ct);
        var cls = e.ClassId is { } cid ? await db.Classes.Where(c => c.ClassId == cid).Select(c => new { c.Code, c.Name, c.StartDate, c.EndDate }).SingleAsync(ct) : null;
        var modules = await db.Modules.Where(m => m.CourseVersionId == e.CourseVersionId).OrderBy(m => m.SortOrder)
            .Select(m => new { m.ModuleId, m.Title }).ToListAsync(ct);
        var docVersionIds = s.Activities.Where(a => a.DocumentVersionId != null).Select(a => a.DocumentVersionId!.Value).ToArray();
        var docNames = await db.DocumentVersions.Where(v => docVersionIds.Contains(v.DocumentVersionId))
            .ToDictionaryAsync(v => v.DocumentVersionId, v => v.FileName, ct);
        var sessions = e.ClassId is { } classId
            ? await db.ClassSessions.Where(x => x.ClassId == classId).OrderBy(x => x.StartTime).ToListAsync(ct)
            : new();
        var attendance = e.ClassId is not null
            ? await db.Attendances.Where(x => x.EnrollmentId == e.EnrollmentId).ToDictionaryAsync(x => x.SessionId, x => x.Status, ct)
            : new();

        var instructorIds = sessions.Select(x => x.InstructorId).Distinct().ToArray();
        var instructors = await db.Users.Where(u => instructorIds.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId, u => u.FullName, ct);
        var attempts = (await db.QuizAttempts.Where(x => x.EnrollmentId == e.EnrollmentId)
            .Select(x => new { x.ActivityId, x.AttemptNo, At = x.SubmittedAt ?? x.StartedAt }).ToListAsync(ct)).ToLookup(x => x.ActivityId);
        var submissions = (await db.AssignmentSubmissions.Where(x => x.EnrollmentId == e.EnrollmentId)
            .Select(x => new { x.ActivityId, x.SubmissionNo, x.SubmittedAt, x.Status }).ToListAsync(ct)).ToLookup(x => x.ActivityId);

        LearnAssessment? AssessmentOf(Data.Entities.LearningActivity a)
        {
            if (a.ActivityType == ActivityTypes.Quiz)
                return new(null, attempts[a.ActivityId].Count(), attempts[a.ActivityId].MaxBy(x => x.AttemptNo)?.At, false);
            if (a.ActivityType != ActivityTypes.Assignment) return null;
            var last = submissions[a.ActivityId].MaxBy(x => x.SubmissionNo);
            return new(AssessmentRules.AssignmentDue(a.DueOffsetDays, cls?.StartDate, ClassRules.Today(e.EnrolledAt)),
                submissions[a.ActivityId].Count(), last?.SubmittedAt, last?.Status == SubmissionStatus.Submitted);
        }

        var facts = s.Facts;
        var completed = s.Completed;
        var activities = s.Activities.OrderBy(a => modules.FindIndex(m => m.ModuleId == a.ModuleId)).ThenBy(a => a.SortOrder).ToList();
        LearnActivity Map(Data.Entities.LearningActivity a) => new(
            a.ActivityId, a.ModuleId, a.Title, a.Description, a.ActivityType, a.IsRequired, a.EstimatedMinutes, a.PrerequisiteActivityId,
            LearningRules.LockReason(facts[a.ActivityId], facts, completed), ProgressOf(s, a),
            a.ContentPath is not null || a.DocumentVersionId is not null,
            a.DocumentVersionId is { } dv ? docNames.GetValueOrDefault(dv) : a.ContentPath is { } p ? Path.GetFileName(p) : null,
            a.VideoDurationSec, a.MinWatchPercent, a.RequireReadConfirm, a.PassScore, a.TimeLimitMinutes, a.MaxAttempts, a.Instructions,
            a.DueOffsetDays, a.RequireAttendance,
            sessions.Where(x => x.ActivityId == a.ActivityId)
                .Select(x => new LearnSession(x.SessionId, x.StartTime, x.EndTime, x.Location, x.MeetingUrl, x.Preparation, x.Status,
                    attendance.GetValueOrDefault(x.SessionId), instructors.GetValueOrDefault(x.InstructorId, ""))).ToArray(),
            AssessmentOf(a));
        var mapped = activities.Select(Map).ToList();

        // Tiếp tục học (FR04-05): hoạt động truy cập gần nhất chưa hoàn thành, nếu không thì hoạt động mở đầu tiên chưa hoàn thành
        var resume = mapped.Where(a => a.LockReason is null && a.Progress.Status != ProgressStatus.Completed && a.Progress.LastAccessAt != null)
                         .MaxBy(a => a.Progress.LastAccessAt)?.ActivityId
                     ?? mapped.FirstOrDefault(a => a.LockReason is null && a.Progress.Status != ProgressStatus.Completed)?.ActivityId
                     ?? mapped.FirstOrDefault()?.ActivityId;

        var required = s.Activities.Where(a => a.IsRequired).ToList();
        var today = ClassRules.Today(DateTime.UtcNow);
        return new LearnView(
            new LearnEnrollment(e.EnrollmentId, e.CourseId, head.Code, head.Name, head.DeliveryMode, version.VersionNo, e.ClassId, cls?.Code, cls?.Name,
                e.Source, e.Status, e.ProgressPercent, e.DueDate, EnrollmentRules.IsActive(e.Status) && e.DueDate is { } d && d < today,
                e.Result, e.CompletedAt, required.Count, required.Count(a => completed.Contains(a.ActivityId)), LearningService.CanRecord(e.Status),
                e.EnrolledAt, e.FinalScore, e.FinalizedAt, head.Description, head.Objectives, head.TargetAudience, version.EstimatedHours,
                cls?.StartDate, cls?.EndDate),
            modules.Select(m => new LearnModule(m.ModuleId, m.Title, mapped.Where(a => a.ModuleId == m.ModuleId).ToArray())).ToArray(),
            resume);
    }

    /// <summary>
    /// Mở hoạt động: ghi thời điểm truy cập, bắt đầu học. Tài liệu không yêu cầu xác nhận đọc thì hoàn thành khi mở
    /// (đặc tả CSDL 3.23); buổi học chỉ xem lịch, không ghi tiến độ (hoàn thành theo điểm danh).
    /// </summary>
    [HttpPost("{enrollmentId:int}/activities/{activityId:int}/open")]
    public async Task<ActivityState> Open(int enrollmentId, int activityId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await learning.LockAsync(enrollmentId, ct);
        var s = await learning.LoadAsync(enrollmentId, ct);
        var a = learning.ActivityFor(s, activityId, forWrite: false);
        if (!LearningService.CanRecord(s.Enrollment.Status) || a.ActivityType == ActivityTypes.Session) return StateOf(s, a, false);

        var now = Clock.UtcNowSeconds();
        var p = learning.ProgressFor(s, a);
        p.LastAccessAt = now;
        if (p.Status == ProgressStatus.NotStarted) p.Status = ProgressStatus.InProgress;
        if (a.ActivityType == ActivityTypes.Document && LearningRules.DocumentCompleted(a.RequireReadConfirm, opened: true, p.ReadConfirmedAt != null))
            LearningService.Complete(p, now);
        return await FinishAsync(s, a, now, ct);
    }

    /// <summary>
    /// Nhịp xem video (máy khách gửi khoảng 10 giây/lần và khi tạm dừng/kết thúc). Thời gian thực tính từ lần ghi trước trên
    /// máy chủ; đoạn tua tới hoặc dài hơn thời gian đã trôi không được cộng (FR04-04). Vị trí tiếp tục luôn được lưu (FR04-05).
    /// </summary>
    [HttpPost("{enrollmentId:int}/activities/{activityId:int}/heartbeat")]
    public async Task<ActivityState> Heartbeat(int enrollmentId, int activityId, HeartbeatRequest req, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await learning.LockAsync(enrollmentId, ct);
        var s = await learning.LoadAsync(enrollmentId, ct);
        var a = learning.ActivityFor(s, activityId, forWrite: true);
        if (a.ActivityType != ActivityTypes.Video || a.VideoDurationSec is not > 0)
            throw new BusinessException("Hoạt động không phải video có thời lượng.");
        var now = Clock.UtcNowSeconds();
        var p = learning.ProgressFor(s, a);
        var elapsed = p.LastAccessAt is { } last ? Math.Max(0, (now - last).TotalSeconds) : 0;
        var duration = a.VideoDurationSec.Value;
        p.WatchedSeconds = LearningRules.AdvanceWatched(p.WatchedSeconds ?? 0, req.From, req.To, elapsed, duration);
        p.LastPositionSec = (int)Math.Clamp(Math.Floor(req.Position), 0, duration);
        p.LastAccessAt = now;
        if (p.Status == ProgressStatus.NotStarted) p.Status = ProgressStatus.InProgress;
        if (LearningRules.VideoCompleted(p.WatchedSeconds, duration, a.MinWatchPercent)) LearningService.Complete(p, now);
        return await FinishAsync(s, a, now, ct);
    }

    /// <summary>Xác nhận đã đọc tài liệu (FR04-04) — chỉ cho hoạt động tài liệu.</summary>
    [HttpPost("{enrollmentId:int}/activities/{activityId:int}/confirm-read")]
    public async Task<ActivityState> ConfirmRead(int enrollmentId, int activityId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await learning.LockAsync(enrollmentId, ct);
        var s = await learning.LoadAsync(enrollmentId, ct);
        var a = learning.ActivityFor(s, activityId, forWrite: true);
        if (a.ActivityType != ActivityTypes.Document) throw new BusinessException("Chỉ xác nhận đọc cho hoạt động tài liệu.");
        var now = Clock.UtcNowSeconds();
        var p = learning.ProgressFor(s, a);
        p.ReadConfirmedAt ??= now;
        p.LastAccessAt = now;
        LearningService.Complete(p, now);
        return await FinishAsync(s, a, now, ct);
    }

    private async Task<ActivityState> FinishAsync(LearningState s, Data.Entities.LearningActivity a, DateTime now, CancellationToken ct)
    {
        var wasCompleted = s.Enrollment.Status == EnrollmentStatus.Completed;
        await learning.RecomputeAsync(s, now, started: true, ct);
        await learning.SaveAsync(ct);
        await db.Database.CommitTransactionAsync(ct);
        return StateOf(s, a, !wasCompleted && s.Enrollment.Status == EnrollmentStatus.Completed);
    }

    private static ActivityState StateOf(LearningState s, Data.Entities.LearningActivity a, bool courseCompleted)
    {
        var p = ProgressOf(s, a);
        return new ActivityState(a.ActivityId, p, p.Status == ProgressStatus.Completed, s.Enrollment.Status, s.Enrollment.ProgressPercent, courseCompleted);
    }

    private static LearnProgress ProgressOf(LearningState s, Data.Entities.LearningActivity a)
    {
        var p = s.Progress.GetValueOrDefault(a.ActivityId);
        return new LearnProgress(p?.Status ?? ProgressStatus.NotStarted, p?.WatchedSeconds,
            a.ActivityType == ActivityTypes.Video ? LearningRules.WatchPercent(p?.WatchedSeconds, a.VideoDurationSec) : 0m,
            p?.LastPositionSec, p?.ReadConfirmedAt, p?.BestScore, p?.LastAccessAt, p?.CompletedAt);
    }
}
