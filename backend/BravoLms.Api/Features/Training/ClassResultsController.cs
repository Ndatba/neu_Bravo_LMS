using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Learning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Training;

public record AttendanceLearner(int EnrollmentId, int UserId, string EmployeeCode, string FullName, string? DepartmentName,
    string EnrollmentStatus, string? Status, string? Note, string? RecordedByName, DateTime? RecordedAt);

public record SessionAttendanceView(int SessionId, int ClassId, int ActivityId, string ActivityTitle, bool RequireAttendance,
    DateTime StartTime, DateTime EndTime, string SessionStatus, string InstructorName, bool CanRecord, string? Block,
    AttendanceLearner[] Learners);

public record AttendanceItem(int EnrollmentId, [Required] string Status, [MaxLength(500)] string? Note);

public record SaveAttendanceRequest([Required] AttendanceItem[] Items);

public record TrackingActivity(int ActivityId, string Title, string ModuleTitle, string ActivityType, bool IsRequired,
    decimal? PassScore, bool RequireAttendance);

/// <summary>Ô của ma trận theo dõi: trạng thái tiến độ, điểm (quiz/bài tập), mô tả ngắn, còn chờ chấm.</summary>
public record TrackingCell(int ActivityId, string Status, decimal? Score, string? Detail, bool Pending);

public record TrackingLearner(int EnrollmentId, int UserId, string EmployeeCode, string FullName, string? DepartmentName,
    string Status, string? Result, decimal ProgressPercent, decimal? FinalScore, DateOnly? DueDate, DateTime? CompletedAt,
    TrackingCell[] Cells, string[] Missing);

public record ClassTracking(int ClassId, string ClassCode, string ClassStatus, bool Finalized, DateTime? FinalizedAt,
    string? FinalizedByName, bool CanFinalize, string[] FinalizeIssues, string[] Warnings, int WillFailCount,
    TrackingActivity[] Activities, TrackingLearner[] Learners);

/// <summary>
/// Học Blended phía lớp (S9, AD05): điểm danh theo buổi (FR04-14, FR04-15, BR-08), ma trận theo dõi học viên × hoạt động
/// (FR04-16) và chốt kết quả lớp (FR04-19). QLĐT mọi lớp; GV lớp được phân công (BR-04, AT-10) — chốt kết quả chỉ QLĐT.
/// </summary>
[ApiController]
[Route("api/classes/{id:int}")]
[Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
public class ClassResultsController(AppDbContext db, ScopeService scope, AuditService audit, Notifier notifier, LearningService learning)
    : ControllerBase
{
    private const string Entity = "Class";
    internal const string FinalizeAction = "CLASS_FINALIZE";

    // ───────── Điểm danh ─────────

    [HttpGet("sessions/{sessionId:int}/attendance")]
    public async Task<SessionAttendanceView> Attendance(int id, int sessionId, CancellationToken ct)
    {
        await scope.EnsureCanManageClassAsync(id, ct);
        var c = await LoadClass(id, ct);
        var s = await LoadSession(id, sessionId, ct);
        var activity = await db.LearningActivities.SingleAsync(a => a.ActivityId == s.ActivityId, ct);
        var block = await BlockAsync(c, s, ct);
        var records = await db.Attendances.Where(a => a.SessionId == sessionId).ToDictionaryAsync(a => a.EnrollmentId, ct);
        var recorders = records.Values.Select(r => r.RecordedBy).Distinct().ToArray();
        var names = await db.Users.Where(u => recorders.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId, u => u.FullName, ct);
        var learners = (await LearnersOf(id).ToListAsync(ct)).Select(l =>
        {
            var r = records.GetValueOrDefault(l.EnrollmentId);
            return new AttendanceLearner(l.EnrollmentId, l.UserId, l.EmployeeCode, l.FullName, l.DepartmentName, l.Status,
                r?.Status, r?.Note, r is null ? null : names.GetValueOrDefault(r.RecordedBy), r?.RecordedAt);
        }).ToArray();
        var teacher = await db.Users.Where(u => u.UserId == s.InstructorId).Select(u => u.FullName).SingleAsync(ct);
        return new SessionAttendanceView(s.SessionId, id, s.ActivityId, activity.Title, activity.RequireAttendance, s.StartTime, s.EndTime,
            s.Status, teacher, block is null, block, learners);
    }

    /// <summary>
    /// Ghi điểm danh một buổi (một phần hoặc cả lớp). Chỉ học viên ghi danh vào lớp của buổi (BR-08 — CSDL cũng chặn bằng khóa ngoại kép),
    /// ghi danh chưa rút/hủy. Buổi chuyển "Đã diễn ra"; tiến độ hoạt động buổi học và kết quả ghi danh được xét lại ngay (AD05 nhánh 2).
    /// Thay đổi điểm danh cũ ghi AuditLogs kèm giá trị cũ.
    /// </summary>
    [HttpPut("sessions/{sessionId:int}/attendance")]
    public async Task<SessionAttendanceView> SaveAttendance(int id, int sessionId, SaveAttendanceRequest req, CancellationToken ct)
    {
        await scope.EnsureCanManageClassAsync(id, ct);
        var c = await LoadClass(id, ct);
        var s = await LoadSession(id, sessionId, ct);
        if (await BlockAsync(c, s, ct) is { } block) throw new BusinessException(block, StatusCodes.Status409Conflict, "ATTENDANCE_CLOSED");
        if (req.Items.Length == 0) throw new BusinessException("Chọn ít nhất một học viên để điểm danh.");
        if (req.Items.Select(i => i.EnrollmentId).Distinct().Count() != req.Items.Length)
            throw new BusinessException("Mỗi học viên chỉ điểm danh một lần trong một buổi.");
        if (req.Items.FirstOrDefault(i => !AttendanceStatus.All.Contains(i.Status)) is { } bad)
            throw new BusinessException($"Trạng thái điểm danh không hợp lệ: {bad.Status}.");
        if (req.Items.Any(i => i.Status == AttendanceStatus.Excused && string.IsNullOrWhiteSpace(i.Note)))
            throw new BusinessException("Nhập lý do cho học viên vắng có phép.", code: "EXCUSE_REASON_REQUIRED");

        var ids = req.Items.Select(i => i.EnrollmentId).ToArray();
        var inClass = await db.Enrollments
            .Where(e => ids.Contains(e.EnrollmentId) && e.ClassId == id && !LearningService.BlockedStatuses.Contains(e.Status))
            .Select(e => e.EnrollmentId).ToListAsync(ct);
        if (ids.Except(inClass).Any())
            throw new BusinessException("Chỉ điểm danh học viên đang ghi danh vào lớp của buổi học (BR-08).", code: "NOT_IN_CLASS");

        var now = Clock.UtcNowSeconds();
        var uid = scope.UserId;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await learning.LockClassAsync(id, ct);
        var existing = await db.Attendances.Where(a => a.SessionId == sessionId && ids.Contains(a.EnrollmentId)).ToDictionaryAsync(a => a.EnrollmentId, ct);
        var changes = new List<object>();
        foreach (var item in req.Items)
        {
            var note = string.IsNullOrWhiteSpace(item.Note) ? null : item.Note.Trim();
            if (existing.TryGetValue(item.EnrollmentId, out var row))
            {
                if (row.Status == item.Status && row.Note == note) continue;
                changes.Add(new { item.EnrollmentId, oldStatus = row.Status, newStatus = item.Status, oldNote = row.Note, newNote = note });
                row.Status = item.Status;
                row.Note = note;
                row.RecordedBy = uid;
                row.RecordedAt = now;
            }
            else
            {
                db.Attendances.Add(new Attendance
                {
                    SessionId = sessionId, EnrollmentId = item.EnrollmentId, ClassId = id, Status = item.Status, Note = note,
                    RecordedBy = uid, RecordedAt = now,
                });
                changes.Add(new { item.EnrollmentId, newStatus = item.Status, newNote = note });
            }
        }
        var markDone = s.Status == SessionStatus.Planned;
        if (markDone) s.Status = SessionStatus.Done;
        if (changes.Count == 0 && !markDone) return await Attendance(id, sessionId, ct);
        audit.Log(existing.Count > 0 ? "ATTENDANCE_UPDATE" : "ATTENDANCE_RECORD", Entity, id,
            $"SessionId={sessionId}: {changes.Count} học viên", new { sessionId, changes });
        await db.SaveChangesAsync(ct);

        // Buổi vừa chuyển "Đã diễn ra" có thể hoàn thành hoạt động không yêu cầu điểm danh của cả lớp → xét lại mọi học viên của lớp
        var affected = markDone ? await db.Enrollments.Where(e => e.ClassId == id).ToListAsync(ct)
                                : await db.Enrollments.Where(e => ids.Contains(e.EnrollmentId)).ToListAsync(ct);
        foreach (var e in affected.Where(e => LearningService.CanRecord(e.Status)))
        {
            var state = await learning.StateOfAsync(e, ct);
            var attended = await learning.ApplySessionsAsync(state, now, ct);
            await learning.RecomputeAsync(state, now, started: attended, ct);
        }
        await learning.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return await Attendance(id, sessionId, ct);
    }

    // ───────── Theo dõi lớp, chốt kết quả ─────────

    /// <summary>
    /// Ma trận học viên × hoạt động của lớp (FR04-16): tiến độ, điểm quiz/bài tập, bài chờ chấm, tham dự buổi học,
    /// kết quả ghi danh và các yêu cầu bắt buộc còn thiếu (AD05-A6); kèm điều kiện chốt kết quả.
    /// </summary>
    [HttpGet("tracking")]
    public async Task<ClassTracking> Tracking(int id, CancellationToken ct)
    {
        await scope.EnsureCanManageClassAsync(id, ct);
        var c = await LoadClass(id, ct);
        var activities = await (from a in db.LearningActivities
                                join m in db.Modules on a.ModuleId equals m.ModuleId
                                where a.CourseVersionId == c.CourseVersionId
                                orderby m.SortOrder, a.SortOrder
                                select new TrackingActivity(a.ActivityId, a.Title, m.Title, a.ActivityType, a.IsRequired, a.PassScore, a.RequireAttendance))
            .ToArrayAsync(ct);
        var videos = await db.LearningActivities.Where(a => a.CourseVersionId == c.CourseVersionId && a.ActivityType == ActivityTypes.Video)
            .ToDictionaryAsync(a => a.ActivityId, a => a.VideoDurationSec, ct);
        var learners = await LearnersOf(id).ToListAsync(ct);
        var enrollmentIds = learners.Select(l => l.EnrollmentId).ToArray();
        var enrollments = await db.Enrollments.Where(e => enrollmentIds.Contains(e.EnrollmentId)).ToDictionaryAsync(e => e.EnrollmentId, ct);
        var progress = await db.ActivityProgress.Where(p => enrollmentIds.Contains(p.EnrollmentId)).ToListAsync(ct);
        var attempts = await db.QuizAttempts.Where(q => enrollmentIds.Contains(q.EnrollmentId) && q.Status != AttemptStatus.InProgress)
            .GroupBy(q => new { q.EnrollmentId, q.ActivityId }).Select(g => new { g.Key.EnrollmentId, g.Key.ActivityId, Count = g.Count() })
            .ToListAsync(ct);
        var submissions = await db.AssignmentSubmissions.Where(x => enrollmentIds.Contains(x.EnrollmentId))
            .Select(x => new { x.EnrollmentId, x.ActivityId, x.SubmissionNo, x.Status }).ToListAsync(ct);
        var sessions = await db.ClassSessions.Where(x => x.ClassId == id).ToListAsync(ct);
        var attendance = await db.Attendances.Where(a => a.ClassId == id).ToListAsync(ct);

        var rows = learners.Select(l =>
        {
            var e = enrollments[l.EnrollmentId];
            var missing = new List<string>();
            var cells = activities.Select(a =>
            {
                var p = progress.FirstOrDefault(x => x.EnrollmentId == e.EnrollmentId && x.ActivityId == a.ActivityId);
                var status = p?.Status ?? ProgressStatus.NotStarted;
                string? detail = null;
                var pending = false;
                string? reason = null;
                switch (a.ActivityType)
                {
                    case ActivityTypes.Video:
                        detail = $"{LearningRules.WatchPercent(p?.WatchedSeconds, videos.GetValueOrDefault(a.ActivityId)):0.#}%";
                        break;
                    case ActivityTypes.Quiz:
                        var n = attempts.FirstOrDefault(x => x.EnrollmentId == e.EnrollmentId && x.ActivityId == a.ActivityId)?.Count ?? 0;
                        detail = n == 0 ? "Chưa làm" : $"{n} lần";
                        if (n > 0 && status != ProgressStatus.Completed) reason = "chưa đạt";
                        break;
                    case ActivityTypes.Assignment:
                        var last = submissions.Where(x => x.EnrollmentId == e.EnrollmentId && x.ActivityId == a.ActivityId).MaxBy(x => x.SubmissionNo);
                        pending = submissions.Any(x => x.EnrollmentId == e.EnrollmentId && x.ActivityId == a.ActivityId && x.Status == SubmissionStatus.Submitted);
                        detail = last is null ? "Chưa nộp" : pending ? "Chờ chấm" : $"Đã chấm (lần {last.SubmissionNo})";
                        if (pending) reason = "chờ chấm";
                        else if (last is not null && status != ProgressStatus.Completed) reason = "chưa đạt";
                        break;
                    case ActivityTypes.Session:
                        var marks = sessions.Where(x => x.ActivityId == a.ActivityId && x.Status != SessionStatus.Cancelled)
                            .OrderBy(x => x.StartTime)
                            .Select(x => attendance.FirstOrDefault(r => r.SessionId == x.SessionId && r.EnrollmentId == e.EnrollmentId)?.Status)
                            .ToList();
                        var recorded = marks.Where(m => m is not null).ToList();
                        detail = recorded.Count == 0 ? "Chưa điểm danh" : string.Join(", ", recorded.Select(m => AttendanceLabel(m!)));
                        if (recorded.Count > 0 && status != ProgressStatus.Completed) reason = "vắng";
                        break;
                }
                if (a.IsRequired && status != ProgressStatus.Completed) missing.Add(reason is null ? a.Title : $"{a.Title} ({reason})");
                return new TrackingCell(a.ActivityId, status, a.ActivityType is ActivityTypes.Quiz or ActivityTypes.Assignment ? p?.BestScore : null,
                    detail, pending);
            }).ToArray();
            return new TrackingLearner(e.EnrollmentId, l.UserId, l.EmployeeCode, l.FullName, l.DepartmentName, e.Status, e.Result,
                e.ProgressPercent, e.FinalScore, e.DueDate, e.CompletedAt, cells,
                e.Status == EnrollmentStatus.Completed ? [] : missing.ToArray());
        }).ToArray();

        var finalized = await db.AuditLogs.Where(x => x.Action == FinalizeAction && x.EntityType == Entity && x.EntityId == id)
            .OrderByDescending(x => x.AuditLogId)
            .Select(x => new { x.CreatedAt, Name = db.Users.Where(u => u.UserId == x.UserId).Select(u => u.FullName).FirstOrDefault() })
            .FirstOrDefaultAsync(ct);
        var pendingCount = rows.Sum(r => r.Cells.Count(x => x.Pending && EnrollmentRules.IsActive(r.Status)));
        var issues = BlendedRules.FinalizeIssues(c.Status, finalized is not null, pendingCount);
        var now = DateTime.UtcNow;
        var requireAttendance = activities.Where(a => a.RequireAttendance).Select(a => a.ActivityId).ToHashSet();
        var warnings = sessions
            .Where(x => x.Status != SessionStatus.Cancelled && requireAttendance.Contains(x.ActivityId) && x.StartTime <= now
                        && !attendance.Any(r => r.SessionId == x.SessionId))
            .OrderBy(x => x.StartTime)
            .Select(x => $"Buổi {(x.StartTime + ClassRules.LocalOffset):HH:mm dd/MM/yyyy} chưa điểm danh.")
            .ToList();
        if (finalized is null)
            warnings.AddRange(sessions.Where(x => x.Status == SessionStatus.Planned && x.StartTime > now)
                .Select(x => $"Buổi {(x.StartTime + ClassRules.LocalOffset):HH:mm dd/MM/yyyy} chưa diễn ra."));
        return new ClassTracking(id, c.Code, c.Status, finalized is not null, finalized?.CreatedAt, finalized?.Name,
            scope.IsTrainingManager && issues.Count == 0, issues.ToArray(), warnings.ToArray(),
            rows.Count(r => EnrollmentRules.IsActive(r.Status)), activities, rows);
    }

    /// <summary>
    /// Chốt kết quả lớp (FR04-19): lớp đã kết thúc, chưa chốt, không còn bài chờ chấm. Trong một giao dịch: xét lại từng ghi danh
    /// theo dữ liệu đã ghi nhận; người đủ điều kiện được công nhận hoàn thành, người còn thiếu chuyển <c>CLOSED/FAILED</c>
    /// (BR-09 — kết thúc lớp không tự làm mọi người đạt). Ghi danh của lớp được đánh dấu người chốt/thời điểm chốt; học viên
    /// chưa đạt nhận thông báo kèm yêu cầu còn thiếu.
    /// </summary>
    [HttpPost("finalize")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ClassTracking> Finalize(int id, CancellationToken ct)
    {
        var before = await Tracking(id, ct);
        if (before.Finalized) throw new BusinessException("Lớp đã được chốt kết quả.", StatusCodes.Status409Conflict, "CLASS_FINALIZED");
        if (before.ClassStatus != ClassStatus.Completed)
            throw new BusinessException("Kết thúc lớp trước khi chốt kết quả.", StatusCodes.Status409Conflict, "CLASS_NOT_COMPLETED");
        if (before.FinalizeIssues.Length > 0)
            throw new BusinessException(string.Join(" ", before.FinalizeIssues), StatusCodes.Status422UnprocessableEntity, "FINALIZE_BLOCKED",
                before.FinalizeIssues);

        var c = await LoadClass(id, ct);
        var now = Clock.UtcNowSeconds();
        var uid = scope.UserId;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await learning.LockClassAsync(id, ct);
        var enrollments = await db.Enrollments
            .Where(e => e.ClassId == id && (EnrollmentStatus.Active.Contains(e.Status) || e.Status == EnrollmentStatus.Completed))
            .ToListAsync(ct);
        var passed = new List<int>();
        var failed = new List<Enrollment>();
        foreach (var e in enrollments)
        {
            if (EnrollmentRules.IsActive(e.Status))
            {
                var state = await learning.StateOfAsync(e, ct);
                var attended = await learning.ApplySessionsAsync(state, now, ct);
                await learning.RecomputeAsync(state, now, started: attended, ct);
                if (EnrollmentRules.IsActive(e.Status))
                {
                    var scores = state.Activities
                        .Where(a => a.IsRequired && a.ActivityType is ActivityTypes.Quiz or ActivityTypes.Assignment)
                        .Select(a => state.Progress.GetValueOrDefault(a.ActivityId)?.BestScore).Where(x => x is not null).Select(x => x!.Value).ToList();
                    e.Status = EnrollmentStatus.Closed;
                    e.Result = EnrollmentResults.Failed;
                    e.FinalScore = scores.Count > 0 ? Math.Round(scores.Average(), 2) : null;
                    failed.Add(e);
                }
            }
            if (e.Status == EnrollmentStatus.Completed) passed.Add(e.EnrollmentId);
            e.FinalizedBy = uid;
            e.FinalizedAt = now;
        }
        audit.Log(FinalizeAction, Entity, id, $"Đạt {passed.Count}, chưa đạt {failed.Count}",
            new { passed, failed = failed.Select(e => e.EnrollmentId) });
        foreach (var e in failed)
        {
            var missing = before.Learners.FirstOrDefault(l => l.EnrollmentId == e.EnrollmentId)?.Missing ?? [];
            notifier.Send([e.UserId], NotificationTypes.Enrollment, $"Kết quả lớp {c.Code}: chưa đạt",
                missing.Length > 0 ? "Còn thiếu: " + string.Join("; ", missing) : null, NotificationRefs.Enrollment, e.EnrollmentId);
        }
        await learning.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return await Tracking(id, ct);
    }

    // ───────── hỗ trợ ─────────

    private sealed record LearnerRow(int EnrollmentId, int UserId, string EmployeeCode, string FullName, string? DepartmentName, string Status);

    /// <summary>Học viên của lớp: ghi danh vào lớp chưa rút/hủy (đã hoàn thành/đã chốt vẫn hiện).</summary>
    private IQueryable<LearnerRow> LearnersOf(int classId) =>
        from e in db.Enrollments
        join u in db.Users on e.UserId equals u.UserId
        where e.ClassId == classId && !LearningService.BlockedStatuses.Contains(e.Status)
        orderby u.FullName
        select new LearnerRow(e.EnrollmentId, u.UserId, u.EmployeeCode, u.FullName,
            db.Departments.Where(d => d.DepartmentId == u.DepartmentId).Select(d => d.Name).FirstOrDefault(), e.Status);

    private async Task<string?> BlockAsync(Class c, ClassSession s, CancellationToken ct)
    {
        if (await db.AuditLogs.AnyAsync(x => x.Action == FinalizeAction && x.EntityType == Entity && x.EntityId == c.ClassId, ct))
            return "Lớp đã chốt kết quả, không sửa điểm danh được.";
        return BlendedRules.AttendanceBlock(s.Status, c.Status, s.StartTime, DateTime.UtcNow);
    }

    private static string AttendanceLabel(string status) => status switch
    {
        AttendanceStatus.Present => "Có mặt",
        AttendanceStatus.Absent => "Vắng",
        AttendanceStatus.Excused => "Vắng có phép",
        _ => status,
    };

    private async Task<Class> LoadClass(int id, CancellationToken ct) =>
        await db.Classes.SingleOrDefaultAsync(c => c.ClassId == id, ct)
        ?? throw new BusinessException("Không tìm thấy lớp.", StatusCodes.Status404NotFound);

    private async Task<ClassSession> LoadSession(int classId, int sessionId, CancellationToken ct) =>
        await db.ClassSessions.SingleOrDefaultAsync(s => s.SessionId == sessionId && s.ClassId == classId, ct)
        ?? throw new BusinessException("Không tìm thấy buổi học.", StatusCodes.Status404NotFound);
}
