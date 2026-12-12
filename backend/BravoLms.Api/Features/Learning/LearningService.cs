using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Learning;

/// <summary>Trạng thái học của một ghi danh: hoạt động của phiên bản, tiến độ, tập đã hoàn thành.</summary>
public sealed class LearningState
{
    public required Enrollment Enrollment { get; init; }
    public required List<LearningActivity> Activities { get; init; }
    public required Dictionary<int, ActivityProgress> Progress { get; init; }

    public Dictionary<int, ActivityFacts> Facts => Activities.ToDictionary(a => a.ActivityId,
        a => new ActivityFacts(a.ActivityId, a.ActivityType, a.IsRequired, a.PrerequisiteActivityId, a.Title));

    public HashSet<int> Completed => Progress.Values.Where(p => p.Status == ProgressStatus.Completed).Select(p => p.ActivityId).ToHashSet();

    /// <summary>Số lần làm và còn lần đang mở hay không, theo từng bài kiểm tra có giới hạn lượt.</summary>
    public Dictionary<int, (int Used, bool Open)> Attempts { get; init; } = new();

    /// <summary>Bài kiểm tra đã hết lượt mà chưa đạt: chốt theo điểm cao nhất.</summary>
    public HashSet<int> Exhausted => Activities
        .Where(a => Attempts.TryGetValue(a.ActivityId, out var t)
                    && AssessmentRules.Exhausted(t.Used, a.MaxAttempts, t.Open, Progress.GetValueOrDefault(a.ActivityId)?.BestScore, a.PassScore))
        .Select(a => a.ActivityId).ToHashSet();

    /// <summary>Đã hoàn thành hoặc đã chốt điểm — mở khóa hoạt động kế tiếp và chọn bài học tiếp.</summary>
    public HashSet<int> Settled
    {
        get
        {
            var set = Completed;
            set.UnionWith(Exhausted);
            return set;
        }
    }

    /// <summary>Cả khóa đang bị khóa vì chưa đạt khóa tiên quyết trong chương trình được giao (null = mở).</summary>
    public string? CourseLock { get; set; }

    public string? LockReason(int activityId)
    {
        var facts = Facts;
        return CourseLock ?? LearningRules.LockReason(facts[activityId], facts, Settled);
    }
}

/// <summary>
/// Truy cập học tập của nhân viên (FR04-02 → FR04-05) và xét hoàn thành bản đầu (<c>CompletionService</c> theo kế hoạch S7):
/// chỉ chủ ghi danh, ghi danh chưa bị rút/hủy; hoạt động thuộc đúng phiên bản đã ghi danh; khóa theo tiên quyết.
/// </summary>
public class LearningService(AppDbContext db, ScopeService scope, AuditService audit, Notifier notifier)
{
    /// <summary>Ghi danh không còn quyền học (AD04-A1).</summary>
    public static readonly string[] BlockedStatuses = { EnrollmentStatus.Withdrawn, EnrollmentStatus.Cancelled };

    /// <summary>Ghi nhận tiến độ: ghi danh đang hiệu lực hoặc đã hoàn thành (ôn lại); CLOSED chỉ xem.</summary>
    public static bool CanRecord(string status) =>
        status is EnrollmentStatus.NotStarted or EnrollmentStatus.InProgress or EnrollmentStatus.Completed;

    /// <summary>
    /// Khóa dòng ghi danh tới hết giao dịch để mọi lần ghi tiến độ của cùng một ghi danh chạy lần lượt. Trang học gửi các yêu cầu
    /// song song (nhịp xem video cuối cùng khi rời video và lần mở hoạt động kế tiếp): nếu không khóa, cả hai cùng tạo dòng tiến độ,
    /// hoặc mỗi bên tính <c>ProgressPercent</c> mà không thấy hoạt động bên kia vừa hoàn thành.
    /// Gọi đầu giao dịch, khi chưa có thay đổi nào chờ lưu: thực thể đã đọc trước khi khóa bị bỏ theo dõi để đọc lại bản mới.
    /// </summary>
    public async Task LockAsync(int enrollmentId, CancellationToken ct)
    {
        await db.Database.ExecuteSqlAsync(
            $"DECLARE @n int; SELECT @n = COUNT(*) FROM Enrollments WITH (UPDLOCK, ROWLOCK) WHERE EnrollmentId = {enrollmentId}", ct);
        db.ChangeTracker.Clear();
    }

    /// <summary>Khóa mọi ghi danh của lớp trước khi ghi tiến độ cả lớp (điểm danh, chốt kết quả) — cùng thứ tự khóa với <see cref="LockAsync"/>.</summary>
    public Task LockClassAsync(int classId, CancellationToken ct) => db.Database.ExecuteSqlAsync(
        $"DECLARE @n int; SELECT @n = COUNT(*) FROM Enrollments WITH (UPDLOCK, ROWLOCK) WHERE ClassId = {classId}", ct);

    public async Task<LearningState> LoadAsync(int enrollmentId, CancellationToken ct)
    {
        var e = await db.Enrollments.SingleOrDefaultAsync(x => x.EnrollmentId == enrollmentId, ct)
                ?? throw new BusinessException("Không tìm thấy lượt ghi danh.", StatusCodes.Status404NotFound);
        if (e.UserId != scope.UserId) throw ScopeService.Forbidden(); // FR03-12: không thấy việc học của người khác
        if (BlockedStatuses.Contains(e.Status))
            throw new BusinessException("Lượt ghi danh đã bị rút hoặc hủy, không còn truy cập nội dung.", StatusCodes.Status403Forbidden, "ENROLLMENT_INACTIVE");
        var s = await StateOfAsync(e, ct);
        s.CourseLock = await CourseLockAsync(e, ct);
        return s;
    }

    /// <summary>
    /// Khóa đào tạo đang bị chặn bởi tiên quyết trong các chương trình đang được giao: mã khóa → lý do. Đạt hay chưa lấy theo
    /// <c>vw_PathProgress</c> (có công nhận kết quả cũ — BR-16). Chỉ áp dụng cho ghi danh chưa bắt đầu (<see cref="IsPathLocked"/>).
    /// </summary>
    public async Task<Dictionary<int, string>> PathLocksAsync(int userId, CancellationToken ct) =>
        (await db.Database.SqlQuery<PathLockRow>($"""
            SELECT lpc.CourseId, c.Code, c.Name
            FROM dbo.vw_PathProgress v
            JOIN dbo.LearningPathCourses lpc ON lpc.LearningPathId = v.LearningPathId AND lpc.PrerequisiteCourseId = v.CourseId
            JOIN dbo.Courses c ON c.CourseId = v.CourseId
            WHERE v.UserId = {userId} AND v.IsPassed = 0
            """).ToListAsync(ct))
        .GroupBy(r => r.CourseId)
        .ToDictionary(g => g.Key, g => $"Cần hoàn thành khóa {string.Join(", ", g.Select(r => $"{r.Code} – {r.Name}").Distinct().Order())} trước.");

    private sealed class PathLockRow
    {
        public int CourseId { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
    }

    /// <summary>Đã bắt đầu học thì không khóa ngược lại, kể cả khi được giao chương trình về sau (dùng chung ghi danh, T2).</summary>
    public static bool IsPathLocked(string status) => status == EnrollmentStatus.NotStarted;

    private async Task<string?> CourseLockAsync(Enrollment e, CancellationToken ct) =>
        IsPathLocked(e.Status) ? (await PathLocksAsync(e.UserId, ct)).GetValueOrDefault(e.CourseId) : null;

    public async Task<LearningState> StateOfAsync(Enrollment e, CancellationToken ct)
    {
        var activities = await db.LearningActivities.Where(a => a.CourseVersionId == e.CourseVersionId).ToListAsync(ct);
        var progress = await db.ActivityProgress.Where(p => p.EnrollmentId == e.EnrollmentId).ToDictionaryAsync(p => p.ActivityId, ct);
        var attempts = activities.Any(a => a.MaxAttempts != null)
            ? await db.QuizAttempts.Where(x => x.EnrollmentId == e.EnrollmentId).GroupBy(x => x.ActivityId)
                .Select(g => new { g.Key, Used = g.Count(), Open = g.Count(x => x.Status == AttemptStatus.InProgress) })
                .ToDictionaryAsync(x => x.Key, x => (x.Used, x.Open > 0), ct)
            : new();
        return new LearningState { Enrollment = e, Activities = activities, Progress = progress, Attempts = attempts };
    }

    /// <summary>Hoạt động mở để thao tác: thuộc phiên bản đã ghi danh (BR-07), không bị khóa tiên quyết (FR04-03).</summary>
    public LearningActivity ActivityFor(LearningState s, int activityId, bool forWrite)
    {
        var a = s.Activities.SingleOrDefault(x => x.ActivityId == activityId)
                ?? throw new BusinessException("Hoạt động không thuộc phiên bản bạn đã ghi danh.", StatusCodes.Status404NotFound);
        if (s.LockReason(activityId) is { } reason) throw new BusinessException(reason, StatusCodes.Status409Conflict, "ACTIVITY_LOCKED");
        if (forWrite && !CanRecord(s.Enrollment.Status))
            throw new BusinessException("Lượt ghi danh đã được chốt, chỉ xem lại được nội dung.", StatusCodes.Status409Conflict, "ENROLLMENT_CLOSED");
        return a;
    }

    /// <summary>Dòng tiến độ của hoạt động (tạo khi chưa có), luôn gắn đúng phiên bản của ghi danh (khóa ngoại kép BR-07).</summary>
    public ActivityProgress ProgressFor(LearningState s, LearningActivity a)
    {
        if (s.Progress.TryGetValue(a.ActivityId, out var p)) return p;
        p = new ActivityProgress { EnrollmentId = s.Enrollment.EnrollmentId, ActivityId = a.ActivityId, CourseVersionId = s.Enrollment.CourseVersionId };
        db.ActivityProgress.Add(p);
        s.Progress[a.ActivityId] = p;
        return p;
    }

    public static void Complete(ActivityProgress p, DateTime now)
    {
        if (p.Status == ProgressStatus.Completed) return;
        p.Status = ProgressStatus.Completed;
        p.CompletedAt = now;
    }

    /// <summary>
    /// Xét lại ghi danh sau khi tiến độ thay đổi (FR04-17, FR04-18): bắt đầu học (NOT_STARTED → IN_PROGRESS),
    /// <c>ProgressPercent</c> theo hoạt động bắt buộc, và công nhận hoàn thành (COMPLETED/PASSED) đúng một lần khi mọi hoạt động
    /// bắt buộc đạt tiêu chí của loại — hoạt động tự chọn không xét. <c>FinalScore</c> = trung bình điểm các quiz/bài tập bắt buộc.
    /// Không bao giờ hạ trạng thái đã hoàn thành; gửi thông báo cho học viên khi hoàn thành.
    /// Khóa tự học mà mọi phần bắt buộc đã xong hoặc đã hết lượt làm, trong đó có bài chưa đạt → tự kết thúc CLOSED/FAILED với điểm
    /// cao nhất, để được giao hoặc đăng ký học lại (T4). Lớp Blended không tự kết thúc: QLĐT chốt kết quả lớp (FR04-19).
    /// </summary>
    public async Task RecomputeAsync(LearningState s, DateTime now, bool started, CancellationToken ct)
    {
        var e = s.Enrollment;
        if (!EnrollmentRules.IsActive(e.Status) && e.Status != EnrollmentStatus.Completed) return;
        var facts = s.Facts.Values.ToList();
        var completed = s.Completed;
        e.ProgressPercent = LearningRules.ProgressPercent(facts, completed);
        if (started && e.Status == EnrollmentStatus.NotStarted)
        {
            e.Status = EnrollmentStatus.InProgress;
            e.StartedAt ??= now;
        }
        if (EnrollmentRules.IsActive(e.Status) && LearningRules.CourseCompleted(facts, completed))
        {
            e.StartedAt ??= now;
            e.Status = EnrollmentStatus.Completed;
            e.Result = EnrollmentResults.Passed;
            e.CompletedAt = now;
            e.FinalScore = FinalScoreOf(s);
            audit.Log("ENROLLMENT_COMPLETE", "Enrollment", e.EnrollmentId, "Hoàn thành mọi hoạt động bắt buộc", userId: scope.CurrentUserIdOrNull);
            var course = await db.Courses.Where(c => c.CourseId == e.CourseId).Select(c => c.Code + " – " + c.Name).SingleAsync(ct);
            notifier.Send([e.UserId], NotificationTypes.Enrollment, $"Bạn đã hoàn thành khóa {course}",
                e.FinalScore is { } f ? $"Điểm tổng hợp: {f:0.##}" : null, NotificationRefs.Enrollment, e.EnrollmentId, includeActor: true);
        }
        else if (EnrollmentRules.IsActive(e.Status) && e.ClassId is null && LearningRules.NothingLeft(facts, s.Settled))
        {
            e.StartedAt ??= now;
            e.Status = EnrollmentStatus.Closed;
            e.Result = EnrollmentResults.Failed;
            e.FinalizedAt = now; // FinalizedBy để trống = hệ thống tự kết thúc
            e.FinalScore = FinalScoreOf(s);
            var failed = string.Join("; ", s.Activities.Where(a => a.IsRequired && s.Exhausted.Contains(a.ActivityId)).Select(a => a.Title));
            audit.Log("ENROLLMENT_AUTO_CLOSE", "Enrollment", e.EnrollmentId, $"Hết lượt làm mà chưa đạt: {failed}", userId: scope.CurrentUserIdOrNull);
            var course = await db.Courses.Where(c => c.CourseId == e.CourseId).Select(c => c.Code + " – " + c.Name).SingleAsync(ct);
            notifier.Send([e.UserId], NotificationTypes.Enrollment, $"Kết quả khóa {course}: chưa đạt",
                $"Điểm cao nhất được ghi nhận: {e.FinalScore:0.##}. Đã hết lượt làm: {failed}. Bạn có thể đăng ký học lại nếu khóa đang mở, hoặc liên hệ Quản lý đào tạo.",
                NotificationRefs.Enrollment, e.EnrollmentId, includeActor: true);
        }
    }

    /// <summary>Điểm tổng hợp = trung bình điểm cao nhất của các bài kiểm tra, bài tập bắt buộc đã có điểm.</summary>
    private static decimal? FinalScoreOf(LearningState s)
    {
        var scores = s.Activities
            .Where(a => a.IsRequired && a.ActivityType is ActivityTypes.Quiz or ActivityTypes.Assignment)
            .Select(a => s.Progress.GetValueOrDefault(a.ActivityId)?.BestScore).Where(x => x is not null).Select(x => x!.Value).ToList();
        return scores.Count > 0 ? Math.Round(scores.Average(), 2) : null;
    }

    /// <summary>
    /// Đồng bộ tiến độ các hoạt động buổi học từ điểm danh đã lưu (S9, FR04-15): hoàn thành theo
    /// <see cref="BlendedRules.SessionActivityCompleted"/>; sửa điểm danh thành vắng thì hoạt động trở lại "Đang học" —
    /// trừ khi ghi danh đã được công nhận hoàn thành (không hạ trạng thái). Đọc điểm danh từ CSDL: gọi sau khi đã lưu điểm danh.
    /// Trả true nếu học viên đã tham dự ít nhất một buổi (coi như đã bắt đầu học).
    /// </summary>
    public async Task<bool> ApplySessionsAsync(LearningState s, DateTime now, CancellationToken ct)
    {
        var e = s.Enrollment;
        var sessionActivities = s.Activities.Where(a => a.ActivityType == ActivityTypes.Session).ToList();
        if (sessionActivities.Count == 0 || e.ClassId is not { } classId || !CanRecord(e.Status)) return false;
        var rows = await db.ClassSessions.Where(x => x.ClassId == classId)
            .Select(x => new
            {
                x.ActivityId, x.Status,
                Attendance = db.Attendances.Where(a => a.SessionId == x.SessionId && a.EnrollmentId == e.EnrollmentId).Select(a => a.Status).FirstOrDefault(),
            })
            .ToListAsync(ct);
        var attended = false;
        foreach (var a in sessionActivities)
        {
            var facts = rows.Where(r => r.ActivityId == a.ActivityId).Select(r => new SessionAttendanceFact(r.Status, r.Attendance)).ToList();
            attended |= facts.Any(f => f.SessionStatus != SessionStatus.Cancelled && BlendedRules.IsAttended(f.AttendanceStatus));
            if (BlendedRules.SessionActivityCompleted(a.RequireAttendance, facts))
            {
                var p = ProgressFor(s, a);
                p.LastAccessAt ??= now;
                Complete(p, now);
            }
            else if (s.Progress.TryGetValue(a.ActivityId, out var p) && p.Status == ProgressStatus.Completed && e.Status != EnrollmentStatus.Completed)
            {
                p.Status = ProgressStatus.InProgress;
                p.CompletedAt = null;
            }
        }
        return attended;
    }

    /// <summary>Lưu; nếu vẫn trùng khóa chính dòng tiến độ (đường ghi chưa khóa ghi danh) → coi như thao tác trùng (409, tải lại).</summary>
    public async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            throw new BusinessException("Tiến độ vừa được ghi từ nơi khác; tải lại trang để tiếp tục.", StatusCodes.Status409Conflict, "PROGRESS_CONFLICT");
        }
    }

    /// <summary>
    /// Người học được mở học liệu (tệp) của hoạt động không: có ghi danh chưa rút/hủy đúng phiên bản và hoạt động không bị khóa.
    /// Dùng cho endpoint phát tệp chung (NFR-S04).
    /// </summary>
    public async Task<bool> LearnerCanOpenAsync(LearningActivity a, CancellationToken ct)
    {
        var uid = scope.UserId;
        var enrollments = await db.Enrollments
            .Where(e => e.UserId == uid && e.CourseVersionId == a.CourseVersionId && !BlockedStatuses.Contains(e.Status))
            .OrderBy(e => e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress ? 0 : 1)
            .ToListAsync(ct);
        foreach (var e in enrollments)
        {
            var s = await StateOfAsync(e, ct);
            s.CourseLock = await CourseLockAsync(e, ct);
            if (s.LockReason(a.ActivityId) is null) return true;
        }
        return false;
    }

    // ───────── đối tượng mở đăng ký (FR03-05, FR03-06) ─────────

    /// <summary>Dòng <c>OPEN</c> đang trong thời gian mở và nhân viên hiện tại thuộc đối tượng.</summary>
    public async Task<List<TrainingAssignment>> OpenRowsForMeAsync(CancellationToken ct)
    {
        var uid = scope.UserId;
        var me = await db.Users.Where(u => u.UserId == uid).Select(u => new { u.DepartmentId, u.PositionId }).SingleAsync(ct);
        var parents = await db.Departments.Select(d => new { d.DepartmentId, d.ParentId }).ToDictionaryAsync(d => d.DepartmentId, d => d.ParentId, ct);
        var depts = RegistrationRules.WithAncestors(parents, me.DepartmentId);
        var now = DateTime.UtcNow;
        var rows = await db.TrainingAssignments
            .Where(t => t.Mode == AssignmentModes.Open && t.Status == AssignmentStatus.Active
                        && (t.OpenFrom == null || t.OpenFrom <= now) && (t.OpenUntil == null || t.OpenUntil > now))
            .ToListAsync(ct);
        return rows.Where(t => RegistrationRules.Matches(new OpenTarget(t.TargetType, t.TargetId), depts, me.PositionId)).ToList();
    }
}
