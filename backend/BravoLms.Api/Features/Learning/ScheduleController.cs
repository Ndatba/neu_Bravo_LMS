using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Learning;

public class ScheduleFilter
{
    /// <summary>Ngày đầu (giờ Việt Nam).</summary>
    public DateOnly From { get; set; }
    /// <summary>Ngày cuối (giờ Việt Nam), tối đa 62 ngày sau ngày đầu.</summary>
    public DateOnly To { get; set; }
    /// <summary>QLĐT: xem mọi buổi học của mọi lớp thay vì lịch của mình.</summary>
    public bool All { get; set; }
}

/// <summary>
/// Sự kiện lịch. <c>Kind</c>: SESSION (buổi học) hoặc DUE (hạn hoàn thành khóa). <c>Role</c>: LEARNER (lớp mình học),
/// TEACHER (buổi mình dạy), MANAGER (QLĐT xem toàn bộ).
/// </summary>
public record ScheduleEvent(string Kind, string Role, int? SessionId, int? ClassId, string? ClassCode, int CourseId, string CourseCode,
    string CourseName, string Title, DateTime? StartTime, DateTime? EndTime, DateOnly? Date, string? Location, string? MeetingUrl,
    string? Preparation, string? Status, string? InstructorName, int? EnrollmentId, string? AttendanceStatus);

/// <summary>
/// Lịch học Blended (FR04-06): NV thấy buổi học của lớp mình ghi danh (kèm kết quả điểm danh) và hạn hoàn thành khóa;
/// GV chỉ thấy buổi mình phụ trách (FR04-14); QLĐT xem toàn bộ khi chọn <c>all</c>. Lịch đổi/hủy hiện ngay vì đọc trực tiếp.
/// </summary>
[ApiController]
[Route("api/schedule")]
[Authorize]
public class ScheduleController(AppDbContext db, ScopeService scope) : ControllerBase
{
    [HttpGet]
    public async Task<List<ScheduleEvent>> Get([FromQuery] ScheduleFilter f, CancellationToken ct)
    {
        if (BlendedRules.ValidateRange(f.From, f.To) is { } error) throw new BusinessException(error);
        var (fromUtc, toUtc) = BlendedRules.UtcBounds(f.From, f.To);
        var uid = scope.UserId;
        var events = new List<ScheduleEvent>();

        if (f.All)
        {
            if (!scope.IsTrainingManager) throw ScopeService.Forbidden();
            events.AddRange(await Sessions(db.ClassSessions, fromUtc, toUtc)
                .Select(x => Map(x, "MANAGER", null, null)).ToListAsync(ct));
            return Order(events);
        }

        if (User.IsInRole(RoleCodes.Employee))
        {
            var mine = await (from e in db.Enrollments
                              join s in db.ClassSessions on e.ClassId equals s.ClassId
                              where e.UserId == uid && !LearningService.BlockedStatuses.Contains(e.Status)
                                    && s.StartTime < toUtc && s.EndTime > fromUtc
                              select new { s.SessionId, e.EnrollmentId,
                                  Attendance = db.Attendances.Where(a => a.SessionId == s.SessionId && a.EnrollmentId == e.EnrollmentId)
                                      .Select(a => a.Status).FirstOrDefault() })
                .ToListAsync(ct);
            var ids = mine.Select(m => m.SessionId).ToArray();
            var rows = await Sessions(db.ClassSessions.Where(s => ids.Contains(s.SessionId)), fromUtc, toUtc).ToListAsync(ct);
            events.AddRange(rows.Select(r =>
            {
                var m = mine.First(x => x.SessionId == r.SessionId);
                return Map(r, "LEARNER", m.EnrollmentId, m.Attendance);
            }));

            var due = await db.Enrollments
                .Where(e => e.UserId == uid && (e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress)
                            && e.DueDate >= f.From && e.DueDate <= f.To)
                .Join(db.Courses, e => e.CourseId, c => c.CourseId, (e, c) => new { e, c })
                .Select(x => new { x.e.EnrollmentId, x.e.DueDate, x.e.ClassId, x.c.CourseId, x.c.Code, x.c.Name,
                    ClassCode = db.Classes.Where(k => k.ClassId == x.e.ClassId).Select(k => k.Code).FirstOrDefault() })
                .ToListAsync(ct);
            events.AddRange(due.Select(d => new ScheduleEvent("DUE", "LEARNER", null, d.ClassId, d.ClassCode, d.CourseId, d.Code, d.Name,
                $"Hạn hoàn thành {d.Code}", null, null, d.DueDate, null, null, null, null, null, d.EnrollmentId, null)));
        }

        if (User.IsInRole(RoleCodes.Instructor))
            events.AddRange(await Sessions(db.ClassSessions.Where(s => s.InstructorId == uid), fromUtc, toUtc)
                .Select(x => Map(x, "TEACHER", null, null)).ToListAsync(ct));
        return Order(events);
    }

    private sealed class SessionRow
    {
        public int SessionId { get; init; }
        public int ClassId { get; init; }
        public string ClassCode { get; init; } = "";
        public string ClassStatus { get; init; } = "";
        public int CourseId { get; init; }
        public string CourseCode { get; init; } = "";
        public string CourseName { get; init; } = "";
        public string ActivityTitle { get; init; } = "";
        public DateTime StartTime { get; init; }
        public DateTime EndTime { get; init; }
        public string? Location { get; init; }
        public string? MeetingUrl { get; init; }
        public string? Preparation { get; init; }
        public string Status { get; init; } = "";
        public string InstructorName { get; init; } = "";
    }

    private IQueryable<SessionRow> Sessions(IQueryable<ClassSession> source, DateTime fromUtc, DateTime toUtc) =>
        from s in source
        join c in db.Classes on s.ClassId equals c.ClassId
        join k in db.Courses on c.CourseId equals k.CourseId
        where s.StartTime < toUtc && s.EndTime > fromUtc
        orderby s.StartTime
        select new SessionRow
        {
            SessionId = s.SessionId, ClassId = c.ClassId, ClassCode = c.Code, ClassStatus = c.Status, CourseId = k.CourseId,
            CourseCode = k.Code, CourseName = k.Name,
            ActivityTitle = db.LearningActivities.Where(a => a.ActivityId == s.ActivityId).Select(a => a.Title).First(),
            StartTime = s.StartTime, EndTime = s.EndTime, Location = s.Location, MeetingUrl = s.MeetingUrl, Preparation = s.Preparation,
            Status = s.Status, InstructorName = db.Users.Where(u => u.UserId == s.InstructorId).Select(u => u.FullName).First(),
        };

    private static ScheduleEvent Map(SessionRow r, string role, int? enrollmentId, string? attendance) =>
        new("SESSION", role, r.SessionId, r.ClassId, r.ClassCode, r.CourseId, r.CourseCode, r.CourseName, r.ActivityTitle,
            r.StartTime, r.EndTime, ClassRules.LocalDate(r.StartTime), r.Location, r.MeetingUrl, r.Preparation, r.Status, r.InstructorName,
            enrollmentId, attendance);

    private static List<ScheduleEvent> Order(List<ScheduleEvent> events) =>
        events.OrderBy(e => e.Date).ThenBy(e => e.StartTime ?? DateTime.MaxValue).ThenBy(e => e.Kind).ToList();
}

/// <summary>
/// Nhắc hạn (S9): ghi danh đang hiệu lực có hạn trong 3 ngày tới, buổi học bắt đầu trong 24 giờ tới (học viên của lớp và GV buổi).
/// Mỗi ghi danh nhắc tối đa một lần trong 7 ngày; mỗi người một lần cho mỗi buổi (dời lịch xa thì nhắc lại). Chạy mỗi giờ;
/// tắt khi kiểm thử (test gọi <see cref="RunAsync"/> trực tiếp).
/// </summary>
public class Reminders(IServiceScopeFactory scopes, ILogger<Reminders> logger) : BackgroundService
{
    public static async Task<(int Due, int Sessions)> RunAsync(AppDbContext db, DateTime nowUtc, CancellationToken ct)
    {
        var today = ClassRules.Today(nowUtc);
        var until = today.AddDays(BlendedRules.DueReminderDays);
        var since = nowUtc.AddDays(-7);
        var due = await db.Enrollments
            .Where(e => (e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress)
                        && e.DueDate >= today && e.DueDate <= until
                        && !db.Notifications.Any(n => n.UserId == e.UserId && n.Type == NotificationTypes.DueReminder
                                                      && n.RefType == NotificationRefs.Enrollment && n.RefId == e.EnrollmentId && n.CreatedAt >= since))
            .Join(db.Courses, e => e.CourseId, c => c.CourseId, (e, c) => new { e.EnrollmentId, e.UserId, e.DueDate, e.ProgressPercent, c.Code, c.Name })
            .ToListAsync(ct);
        foreach (var d in due.Where(d => BlendedRules.ShouldRemindDue(d.DueDate, today)))
            db.Notifications.Add(new Notification
            {
                UserId = d.UserId, Type = NotificationTypes.DueReminder, Title = Cut($"Sắp đến hạn hoàn thành khóa {d.Code} – {d.Name}"),
                Content = $"Hạn: {d.DueDate:dd/MM/yyyy}. Tiến độ hiện tại: {d.ProgressPercent:0.##}%.",
                RefType = NotificationRefs.Enrollment, RefId = d.EnrollmentId, CreatedAt = nowUtc,
            });

        var horizon = nowUtc + BlendedRules.SessionReminderAhead;
        var sessions = await db.ClassSessions
            .Where(s => s.Status == SessionStatus.Planned && s.StartTime > nowUtc && s.StartTime <= horizon)
            .Join(db.Classes, s => s.ClassId, c => c.ClassId, (s, c) => new { s.SessionId, s.ClassId, s.InstructorId, s.StartTime, s.Location, s.MeetingUrl, c.Code })
            .ToListAsync(ct);
        var sent = 0;
        foreach (var s in sessions)
        {
            var learners = await db.Enrollments
                .Where(e => e.ClassId == s.ClassId && (e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress))
                .Select(e => e.UserId).ToListAsync(ct);
            var after = s.StartTime - BlendedRules.SessionReminderAhead - TimeSpan.FromHours(1);
            var already = await db.Notifications
                .Where(n => n.Type == NotificationTypes.DueReminder && n.RefType == NotificationRefs.Session && n.RefId == s.SessionId && n.CreatedAt >= after)
                .Select(n => n.UserId).ToListAsync(ct);
            var where = s.Location ?? (s.MeetingUrl is null ? null : "trực tuyến");
            foreach (var uid in learners.Append(s.InstructorId).Distinct().Except(already))
            {
                db.Notifications.Add(new Notification
                {
                    UserId = uid, Type = NotificationTypes.DueReminder,
                    Title = Cut($"Nhắc lịch: lớp {s.Code} học lúc {s.StartTime + ClassRules.LocalOffset:HH:mm dd/MM/yyyy}"),
                    Content = where, RefType = NotificationRefs.Session, RefId = s.SessionId, CreatedAt = nowUtc,
                });
                sent++;
            }
        }
        await db.SaveChangesAsync(ct);
        return (due.Count, sent);
    }

    private static string Cut(string s) => s.Length <= 200 ? s : s[..199] + "…";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var (dueCount, sessionCount) = await RunAsync(db, DateTime.UtcNow, stoppingToken);
                if (dueCount + sessionCount > 0) logger.LogInformation("Đã gửi {Due} nhắc hạn, {Sessions} nhắc lịch buổi học", dueCount, sessionCount);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Không gửi được nhắc hạn");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
