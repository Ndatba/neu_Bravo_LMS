using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Courses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Training;

public record ClassInstructorDto(int UserId, string FullName, string Username, bool IsPrimary);

public record ClassListItem(int ClassId, string Code, string Name, int CourseId, string CourseCode, string CourseName,
    int CourseVersionId, int VersionNo, DateOnly StartDate, DateOnly EndDate, int? Capacity, int EnrolledCount, string Status,
    int SessionCount, DateTime? NextSessionAt, ClassInstructorDto[] Instructors);

public record SessionDto(int SessionId, int ActivityId, string ActivityTitle, int InstructorId, string InstructorName,
    DateTime StartTime, DateTime EndTime, string? Location, string? MeetingUrl, string? Preparation, string Status,
    int AttendanceCount);

public record SessionActivityDto(int ActivityId, string Title, string ModuleTitle, bool IsRequired, int ScheduledCount);

public record ClassDetail(int ClassId, string Code, string Name, int CourseId, string CourseCode, string CourseName,
    int CourseVersionId, int VersionNo, DateOnly StartDate, DateOnly EndDate, int? Capacity, int EnrolledCount, string Status,
    bool ForumEnabled, bool ForumReadOnly, bool CanManage, bool IsOpen, bool CanComplete,
    SessionDto[] Sessions, SessionActivityDto[] SessionActivities, ClassInstructorDto[] Instructors);

/// <summary>Phiên bản xuất bản của khóa Blended đang công bố — nguồn để mở lớp.</summary>
public record ClassSource(int CourseId, string CourseCode, string CourseName, int CourseVersionId, int VersionNo,
    decimal? EstimatedHours, int OpenClassCount);

public record ClassHistoryItem(DateTime At, string Action, string? UserName, string? Note);

public class ClassFilter
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Q { get; set; }
    public int? CourseId { get; set; }
    public string? Status { get; set; }
    /// <summary>Khoảng thời gian: lớp có ngày học giao với khoảng này.</summary>
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    /// <summary>Giảng viên phụ trách lớp; <c>0</c> = lớp chưa phân công giảng viên.</summary>
    public int? InstructorId { get; set; }
    /// <summary><c>AVAILABLE</c> còn chỗ, <c>FULL</c> đã đầy, <c>UNLIMITED</c> không giới hạn.</summary>
    public string? Seats { get; set; }
    /// <summary>Lớp đã kết thúc nhưng chưa chốt kết quả.</summary>
    public bool NeedsFinalize { get; set; }
}

public record CreateClassRequest(
    int CourseVersionId,
    [Required, MaxLength(30)] string Code,
    [Required, MaxLength(250)] string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    [Range(1, 10000)] int? Capacity,
    bool ForumEnabled = true);

public record UpdateClassRequest(
    [Required, MaxLength(250)] string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    [Range(1, 10000)] int? Capacity,
    bool ForumEnabled = true);

public record SetClassInstructorsRequest([Required] InstructorAssignmentItem[] Instructors);

public record SessionRequest(
    int ActivityId,
    int InstructorId,
    DateTime StartTime,
    DateTime EndTime,
    [MaxLength(300)] string? Location,
    [MaxLength(500)] string? MeetingUrl,
    [MaxLength(1000)] string? Preparation);

public record ReasonRequest([Required] string Reason);

/// <summary>
/// FR03-03 Mở lớp Blended, FR03-04 Lập lịch và phân công GV lớp, FR03-11 Kết thúc/hủy lớp.
/// QLĐT quản lý mọi lớp; GV xem lớp mình được phân công (InstructorAssignments.ClassId — BR-04).
/// Trạng thái: Nháp ⇄ Đã lập lịch (tự tính theo buổi học) → Đang diễn ra (tự chuyển khi tới ngày, <see cref="ClassLifecycle"/>)
/// → Đã kết thúc; Hủy được khi lớp còn mở. Lý do hủy lớp/hủy buổi ghi AuditLogs.
/// </summary>
[ApiController]
[Route("api/classes")]
[Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
public class ClassesController(AppDbContext db, ScopeService scope, AuditService audit, Notifier notifier) : ControllerBase
{
    private const string Entity = "Class";

    [HttpGet]
    public async Task<PagedResult<ClassListItem>> List([FromQuery] ClassFilter f, CancellationToken ct)
    {
        var query = Visible();
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var kw = f.Q.Trim();
            query = query.Where(c => c.Code.Contains(kw) || c.Name.Contains(kw));
        }
        if (f.CourseId is { } cid) query = query.Where(c => c.CourseId == cid);
        if (!string.IsNullOrWhiteSpace(f.Status)) query = query.Where(c => c.Status == f.Status);
        if (f.From is { } from) query = query.Where(c => c.EndDate >= from);
        if (f.To is { } to) query = query.Where(c => c.StartDate <= to);
        if (f.InstructorId is { } ins)
            query = ins == 0
                ? query.Where(c => !db.InstructorAssignments.Any(a => a.ClassId == c.ClassId))
                : query.Where(c => db.InstructorAssignments.Any(a => a.ClassId == c.ClassId && a.UserId == ins));
        query = f.Seats switch
        {
            "AVAILABLE" => query.Where(c => c.Capacity == null || c.EnrolledCount < c.Capacity),
            "FULL" => query.Where(c => c.Capacity != null && c.EnrolledCount >= c.Capacity),
            "UNLIMITED" => query.Where(c => c.Capacity == null),
            _ => query,
        };
        if (f.NeedsFinalize) query = NeedsFinalize(db, query);
        var now = DateTime.UtcNow;
        // Lớp còn hoạt động trước, buổi sắp tới gần nhất lên đầu; lớp đã kết thúc/hủy xếp theo ngày mới nhất
        var page = await query
            .OrderBy(c => c.Status == ClassStatus.Completed || c.Status == ClassStatus.Cancelled)
            .ThenBy(c => db.ClassSessions.Any(s => s.ClassId == c.ClassId && s.Status == SessionStatus.Planned && s.StartTime >= now) ? 0 : 1)
            .ThenBy(c => db.ClassSessions.Where(s => s.ClassId == c.ClassId && s.Status == SessionStatus.Planned && s.StartTime >= now)
                .Min(s => (DateTime?)s.StartTime))
            .ThenByDescending(c => c.StartDate).ThenBy(c => c.Code)
            .Select(c => new
            {
                c.ClassId, c.Code, c.Name, c.CourseId,
                CourseCode = db.Courses.Where(x => x.CourseId == c.CourseId).Select(x => x.Code).First(),
                CourseName = db.Courses.Where(x => x.CourseId == c.CourseId).Select(x => x.Name).First(),
                c.CourseVersionId,
                VersionNo = db.CourseVersions.Where(v => v.CourseVersionId == c.CourseVersionId).Select(v => v.VersionNo).First(),
                c.StartDate, c.EndDate, c.Capacity, c.EnrolledCount, c.Status,
                SessionCount = db.ClassSessions.Count(s => s.ClassId == c.ClassId && s.Status != SessionStatus.Cancelled),
                NextSessionAt = db.ClassSessions.Where(s => s.ClassId == c.ClassId && s.Status == SessionStatus.Planned && s.StartTime >= now)
                    .OrderBy(s => s.StartTime).Select(s => (DateTime?)s.StartTime).FirstOrDefault(),
            })
            .ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);
        var instructors = await InstructorsOf(page.Items.Select(i => i.ClassId).ToArray(), ct);
        return new PagedResult<ClassListItem>(page.Items.Select(i => new ClassListItem(i.ClassId, i.Code, i.Name, i.CourseId,
                i.CourseCode, i.CourseName, i.CourseVersionId, i.VersionNo, i.StartDate, i.EndDate, i.Capacity, i.EnrolledCount,
                i.Status, i.SessionCount, i.NextSessionAt, instructors.GetValueOrDefault(i.ClassId, []))).ToList(),
            page.Total, page.Page, page.PageSize);
    }

    /// <summary>
    /// Lớp chờ QLĐT khép lại: đang diễn ra nhưng đã qua ngày kết thúc (giờ Việt Nam), hoặc đã kết thúc mà chưa có bản ghi chốt kết quả
    /// (AuditLogs <c>CLASS_FINALIZE</c>) — dùng chung với bảng việc cần xử lý.
    /// </summary>
    internal static IQueryable<Class> NeedsFinalize(AppDbContext db, IQueryable<Class> classes) =>
        NeedsFinalize(db, classes, ClassRules.Today(DateTime.UtcNow));

    private static IQueryable<Class> NeedsFinalize(AppDbContext db, IQueryable<Class> classes, DateOnly today) =>
        classes.Where(c => (c.Status == ClassStatus.InProgress && c.EndDate < today) || c.Status == ClassStatus.Completed
                           && !db.AuditLogs.Any(l => l.EntityType == Entity && l.Action == ClassResultsController.FinalizeAction && l.EntityId == c.ClassId));

    /// <summary>Phiên bản đang xuất bản của các khóa Blended đang công bố — chỉ những phiên bản này mới mở lớp được (BR-01, AT-03).</summary>
    [HttpGet("sources")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<List<ClassSource>> Sources(CancellationToken ct) =>
        db.CourseVersions
            .Where(v => v.Status == VersionStatus.Published && v.Course!.DeliveryMode == DeliveryModes.Blended
                        && v.Course.Status == CourseStatus.Active)
            .OrderBy(v => v.Course!.Code)
            .Select(v => new ClassSource(v.CourseId, v.Course!.Code, v.Course.Name, v.CourseVersionId, v.VersionNo, v.EstimatedHours,
                db.Classes.Count(c => c.CourseId == v.CourseId && ClassRules.OpenStatuses.Contains(c.Status))))
            .ToListAsync(ct);

    [HttpGet("{id:int}")]
    public async Task<ClassDetail> Get(int id, CancellationToken ct)
    {
        await scope.EnsureCanManageClassAsync(id, ct);
        var c = await Load(id, ct);
        var course = await db.Courses.Where(x => x.CourseId == c.CourseId).Select(x => new { x.Code, x.Name }).SingleAsync(ct);
        var versionNo = await db.CourseVersions.Where(v => v.CourseVersionId == c.CourseVersionId).Select(v => v.VersionNo).SingleAsync(ct);

        var sessions = await db.ClassSessions.Where(s => s.ClassId == id)
            .OrderBy(s => s.StartTime)
            .Select(s => new SessionDto(s.SessionId, s.ActivityId,
                db.LearningActivities.Where(a => a.ActivityId == s.ActivityId).Select(a => a.Title).First(),
                s.InstructorId, db.Users.Where(u => u.UserId == s.InstructorId).Select(u => u.FullName).First(),
                s.StartTime, s.EndTime, s.Location, s.MeetingUrl, s.Preparation, s.Status,
                db.Attendances.Count(a => a.SessionId == s.SessionId)))
            .ToArrayAsync(ct);
        var activities = await SessionActivities(c.CourseVersionId)
            .Select(x => new SessionActivityDto(x.Activity.ActivityId, x.Activity.Title, x.Module.Title, x.Activity.IsRequired,
                db.ClassSessions.Count(s => s.ClassId == id && s.ActivityId == x.Activity.ActivityId && s.Status != SessionStatus.Cancelled)))
            .ToArrayAsync(ct);
        var today = ClassRules.Today(DateTime.UtcNow);
        var tm = scope.IsTrainingManager;
        return new ClassDetail(c.ClassId, c.Code, c.Name, c.CourseId, course.Code, course.Name, c.CourseVersionId, versionNo,
            c.StartDate, c.EndDate, c.Capacity, c.EnrolledCount, c.Status, c.ForumEnabled, c.ForumReadOnly,
            CanManage: tm, IsOpen: ClassRules.IsOpen(c.Status), CanComplete: tm && ClassRules.CanComplete(c.Status, c.StartDate, today),
            sessions, activities, (await InstructorsOf([id], ct)).GetValueOrDefault(id, []));
    }

    [HttpPost]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ActionResult<ClassDetail>> Create(CreateClassRequest req, CancellationToken ct)
    {
        var version = await db.CourseVersions.Include(v => v.Course).SingleOrDefaultAsync(v => v.CourseVersionId == req.CourseVersionId, ct)
                      ?? throw new BusinessException("Không tìm thấy phiên bản khóa đào tạo.", StatusCodes.Status404NotFound);
        if (version.Course!.DeliveryMode != DeliveryModes.Blended)
            throw new BusinessException("Khóa tự học trực tuyến học thẳng theo phiên bản, không mở lớp.", code: "NOT_BLENDED");
        if (version.Status != VersionStatus.Published)
            throw new BusinessException("Chỉ mở lớp từ phiên bản đang xuất bản (BR-01).", code: "VERSION_NOT_PUBLISHED");
        if (version.Course.Status != CourseStatus.Active)
            throw new BusinessException("Khóa đào tạo đã ngừng hoạt động, không mở lớp mới được.", code: "COURSE_ARCHIVED");

        var code = req.Code.Trim().ToUpperInvariant();
        if (!PathRules.IsValidCode(code)) throw new BusinessException("Mã lớp chỉ gồm chữ in hoa không dấu, số và các dấu . _ -");
        if (await db.Classes.AnyAsync(c => c.Code == code, ct)) throw new BusinessException("Mã lớp đã tồn tại.", StatusCodes.Status409Conflict);
        if (ClassRules.ValidateDates(req.StartDate, req.EndDate) is { } dateError) throw new BusinessException(dateError);
        if (req.EndDate < ClassRules.Today(DateTime.UtcNow)) throw new BusinessException("Không mở lớp đã qua ngày kết thúc.");

        var cls = new Class
        {
            CourseVersionId = version.CourseVersionId, CourseId = version.CourseId, Code = code, Name = req.Name.Trim(),
            StartDate = req.StartDate, EndDate = req.EndDate, Capacity = req.Capacity, Status = ClassStatus.Draft,
            ForumEnabled = req.ForumEnabled,
        };
        db.Classes.Add(cls);
        await db.SaveChangesAsync(ct);
        audit.Log("CLASS_CREATE", Entity, cls.ClassId, data: new { cls.Code, cls.Name, cls.CourseVersionId, cls.StartDate, cls.EndDate, cls.Capacity });
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = cls.ClassId }, await Get(cls.ClassId, ct));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ClassDetail> Update(int id, UpdateClassRequest req, CancellationToken ct)
    {
        var c = await LoadOpen(id, ct);
        if (ClassRules.ValidateDates(req.StartDate, req.EndDate) is { } dateError) throw new BusinessException(dateError);
        if (req.Capacity is { } cap && cap < c.EnrolledCount)
            throw new BusinessException($"Lớp đã có {c.EnrolledCount} học viên; sức chứa không được nhỏ hơn số này.");
        var outside = (await ActiveSessions(id).ToListAsync(ct))
            .FirstOrDefault(s => ClassRules.LocalDate(s.StartTime) < req.StartDate || ClassRules.LocalDate(s.StartTime) > req.EndDate);
        if (outside is not null)
            throw new BusinessException($"Buổi ngày {ClassRules.LocalDate(outside.StartTime):dd/MM/yyyy} nằm ngoài khoảng thời gian mới; dời hoặc hủy buổi đó trước.");

        var before = new { c.Name, c.StartDate, c.EndDate, c.Capacity };
        c.Name = req.Name.Trim();
        c.StartDate = req.StartDate;
        c.EndDate = req.EndDate;
        c.Capacity = req.Capacity;
        c.ForumEnabled = req.ForumEnabled;
        audit.Log("CLASS_UPDATE", Entity, id, data: new { before, after = new { c.Name, c.StartDate, c.EndDate, c.Capacity } });
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>Đặt lại GV lớp (tối đa một người chính). Không bỏ được GV còn dạy buổi chưa diễn ra; GV mới nhận thông báo.</summary>
    [HttpPut("{id:int}/instructors")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ClassDetail> SetInstructors(int id, SetClassInstructorsRequest req, CancellationToken ct)
    {
        var c = await LoadOpen(id, ct);
        var items = req.Instructors.DistinctBy(i => i.UserId).ToArray();
        if (items.Count(i => i.IsPrimary) > 1) throw new BusinessException("Chỉ chọn một giảng viên chính.");
        var ids = items.Select(i => i.UserId).ToArray();
        var valid = await db.Users.Where(u => ids.Contains(u.UserId) && u.Status == UserStatus.Active
                                              && u.Roles.Any(r => r.RoleCode == RoleCodes.Instructor))
            .Select(u => u.UserId).ToListAsync(ct);
        if (ids.Except(valid).Any()) throw new BusinessException("Chỉ phân công được tài khoản đang hoạt động có vai trò Giảng viên.");

        var current = await db.InstructorAssignments.Where(a => a.ClassId == id).ToListAsync(ct);
        var removed = current.Where(a => !ids.Contains(a.UserId)).ToList();
        var removedIds = removed.Select(r => r.UserId).ToArray();
        var busy = await db.ClassSessions.Where(s => s.ClassId == id && s.Status == SessionStatus.Planned && removedIds.Contains(s.InstructorId))
            .Select(s => db.Users.Where(u => u.UserId == s.InstructorId).Select(u => u.FullName).First()).FirstOrDefaultAsync(ct);
        if (busy is not null) throw new BusinessException($"{busy} đang được xếp dạy buổi chưa diễn ra; đổi giảng viên buổi đó trước.");

        db.InstructorAssignments.RemoveRange(removed);
        var added = new List<int>();
        foreach (var item in items)
        {
            var existing = current.FirstOrDefault(a => a.UserId == item.UserId);
            if (existing is not null) existing.IsPrimary = item.IsPrimary;
            else
            {
                db.InstructorAssignments.Add(new InstructorAssignment { UserId = item.UserId, ClassId = id, IsPrimary = item.IsPrimary, AssignedBy = scope.UserId });
                added.Add(item.UserId);
            }
        }
        foreach (var uid in added) audit.Log("INSTRUCTOR_ASSIGN", Entity, id, note: $"UserId={uid}");
        foreach (var a in removed) audit.Log("INSTRUCTOR_REVOKE", Entity, id, note: $"UserId={a.UserId}");
        notifier.Send(added, NotificationTypes.Assignment, $"Bạn được phân công giảng dạy lớp {c.Code} – {c.Name}",
            refType: NotificationRefs.Class, refId: id);
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    // ───────── Buổi học (FR03-04) ─────────

    [HttpPost("{id:int}/sessions")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ClassDetail> AddSession(int id, SessionRequest req, CancellationToken ct)
    {
        var c = await LoadOpen(id, ct);
        var (start, end) = await ValidateSessionAsync(c, req, null, ct);
        var s = new ClassSession
        {
            ClassId = id, CourseVersionId = c.CourseVersionId, ActivityId = req.ActivityId, InstructorId = req.InstructorId,
            StartTime = start, EndTime = end, Location = Clean(req.Location), MeetingUrl = Clean(req.MeetingUrl),
            Preparation = Clean(req.Preparation), Status = SessionStatus.Planned,
        };
        db.ClassSessions.Add(s);
        await db.SaveChangesAsync(ct);
        audit.Log("SESSION_CREATE", Entity, id, note: $"SessionId={s.SessionId}", data: new { s.ActivityId, s.InstructorId, s.StartTime, s.EndTime });
        await NotifyScheduleAsync(c, s, $"Lớp {c.Code} có buổi học mới ngày {Local(s.StartTime)}", ct);
        await RefreshScheduleStatusAsync(c, ct);
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    [HttpPut("{id:int}/sessions/{sessionId:int}")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ClassDetail> UpdateSession(int id, int sessionId, SessionRequest req, CancellationToken ct)
    {
        var c = await LoadOpen(id, ct);
        var s = await LoadSession(id, sessionId, ct);
        if (s.Status != SessionStatus.Planned) throw new BusinessException("Chỉ sửa được buổi học chưa diễn ra và chưa hủy.");
        if (req.ActivityId != s.ActivityId && await db.Attendances.AnyAsync(a => a.SessionId == sessionId, ct))
            throw new BusinessException("Buổi đã có điểm danh, không đổi được hoạt động.");
        var (start, end) = await ValidateSessionAsync(c, req, sessionId, ct);
        var timeChanged = start != s.StartTime || end != s.EndTime;
        var before = new { s.ActivityId, s.InstructorId, s.StartTime, s.EndTime, s.Location, s.MeetingUrl };
        s.ActivityId = req.ActivityId;
        s.InstructorId = req.InstructorId;
        s.StartTime = start;
        s.EndTime = end;
        s.Location = Clean(req.Location);
        s.MeetingUrl = Clean(req.MeetingUrl);
        s.Preparation = Clean(req.Preparation);
        audit.Log("SESSION_UPDATE", Entity, id, note: $"SessionId={sessionId}", data: new { before, after = new { s.ActivityId, s.InstructorId, s.StartTime, s.EndTime, s.Location, s.MeetingUrl } });
        if (timeChanged || before.Location != s.Location || before.MeetingUrl != s.MeetingUrl)
            await NotifyScheduleAsync(c, s, $"Lớp {c.Code}: buổi học đổi sang {Local(s.StartTime)}", ct);
        await RefreshScheduleStatusAsync(c, ct);
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>Hủy buổi (giữ lại lịch sử, lý do ghi nhật ký). Buổi bị hủy không tính khi xét lớp đã lập lịch đủ chưa.</summary>
    [HttpPost("{id:int}/sessions/{sessionId:int}/cancel")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ClassDetail> CancelSession(int id, int sessionId, ReasonRequest req, CancellationToken ct)
    {
        var c = await LoadOpen(id, ct);
        var s = await LoadSession(id, sessionId, ct);
        if (s.Status != SessionStatus.Planned) throw new BusinessException("Chỉ hủy được buổi học chưa diễn ra.");
        var reason = RequireReason(req);
        s.Status = SessionStatus.Cancelled;
        audit.Log("SESSION_CANCEL", Entity, id, note: $"SessionId={sessionId}: {reason}");
        await NotifyScheduleAsync(c, s, $"Lớp {c.Code}: buổi học ngày {Local(s.StartTime)} bị hủy", ct, reason);
        await RefreshScheduleStatusAsync(c, ct);
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>Xóa buổi nhập nhầm — chỉ khi chưa có điểm danh; ngược lại dùng hủy buổi.</summary>
    [HttpDelete("{id:int}/sessions/{sessionId:int}")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ClassDetail> DeleteSession(int id, int sessionId, CancellationToken ct)
    {
        var c = await LoadOpen(id, ct);
        var s = await LoadSession(id, sessionId, ct);
        if (await db.Attendances.AnyAsync(a => a.SessionId == sessionId, ct))
            throw new BusinessException("Buổi đã có điểm danh, không xóa được; hãy hủy buổi.");
        db.ClassSessions.Remove(s);
        audit.Log("SESSION_DELETE", Entity, id, note: $"SessionId={sessionId}", data: new { s.ActivityId, s.StartTime, s.EndTime });
        await db.SaveChangesAsync(ct);
        await RefreshScheduleStatusAsync(c, ct);
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    // ───────── Kết thúc / hủy lớp (FR03-11) ─────────

    /// <summary>
    /// Kết thúc lớp: không nhận ghi danh mới, diễn đàn lớp chuyển chỉ đọc. Không tự đánh dấu học viên hoàn thành —
    /// kết quả từng người do điều kiện hoàn thành/chốt kết quả quyết định.
    /// </summary>
    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ClassDetail> Complete(int id, CancellationToken ct)
    {
        var c = await Load(id, ct);
        if (!ClassRules.CanComplete(c.Status, c.StartDate, ClassRules.Today(DateTime.UtcNow)))
            throw new BusinessException("Chỉ kết thúc được lớp đã tới ngày bắt đầu và chưa kết thúc/hủy.", StatusCodes.Status409Conflict);
        c.Status = ClassStatus.Completed;
        c.ForumReadOnly = true;
        audit.Log("CLASS_COMPLETE", Entity, id);
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>
    /// Hủy lớp (lý do bắt buộc, ghi AuditLogs <c>CLASS_CANCEL</c>): buổi chưa diễn ra bị hủy, ghi danh đang hiệu lực của lớp
    /// chuyển Hủy (học viên được giao/đăng ký lại lớp khác — T4), học viên và GV nhận thông báo. Dữ liệu học tập đã có giữ nguyên.
    /// </summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ClassDetail> Cancel(int id, ReasonRequest req, CancellationToken ct)
    {
        var c = await LoadOpen(id, ct);
        var reason = RequireReason(req);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var planned = await db.ClassSessions.Where(s => s.ClassId == id && s.Status == SessionStatus.Planned).ToListAsync(ct);
        foreach (var s in planned) s.Status = SessionStatus.Cancelled;
        var enrollments = await db.Enrollments
            .Where(e => e.ClassId == id && EnrollmentStatus.Active.Contains(e.Status)).ToListAsync(ct);
        foreach (var e in enrollments) e.Status = EnrollmentStatus.Cancelled;
        c.EnrolledCount = Math.Max(0, c.EnrolledCount - enrollments.Count);
        c.Status = ClassStatus.Cancelled;
        c.ForumReadOnly = true;
        audit.Log("CLASS_CANCEL", Entity, id, note: reason,
            data: new { cancelledSessions = planned.Count, cancelledEnrollments = enrollments.Select(e => e.EnrollmentId) });
        var teachers = await db.InstructorAssignments.Where(a => a.ClassId == id).Select(a => a.UserId).ToListAsync(ct);
        notifier.Send(enrollments.Select(e => e.UserId).Concat(teachers), NotificationTypes.Schedule,
            $"Lớp {c.Code} – {c.Name} đã bị hủy", reason, NotificationRefs.Class, id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await Get(id, ct);
    }

    [HttpGet("{id:int}/history")]
    public async Task<List<ClassHistoryItem>> History(int id, CancellationToken ct)
    {
        await scope.EnsureCanManageClassAsync(id, ct);
        await Load(id, ct);
        return await (from l in db.AuditLogs
                      where l.EntityType == Entity && l.EntityId == id
                      orderby l.AuditLogId descending
                      select new ClassHistoryItem(l.CreatedAt, l.Action,
                          db.Users.Where(u => u.UserId == l.UserId).Select(u => u.FullName).FirstOrDefault(), l.Note))
            .Take(200).ToListAsync(ct);
    }

    // ───────── hỗ trợ ─────────

    /// <summary>QLĐT: mọi lớp; GV: lớp được phân công.</summary>
    private IQueryable<Class> Visible()
    {
        if (scope.IsTrainingManager) return db.Classes;
        var me = scope.UserId;
        return db.Classes.Where(c => db.InstructorAssignments.Any(a => a.ClassId == c.ClassId && a.UserId == me));
    }

    private async Task<Class> Load(int id, CancellationToken ct) =>
        await db.Classes.SingleOrDefaultAsync(c => c.ClassId == id, ct)
        ?? throw new BusinessException("Không tìm thấy lớp.", StatusCodes.Status404NotFound);

    private async Task<Class> LoadOpen(int id, CancellationToken ct)
    {
        var c = await Load(id, ct);
        if (!ClassRules.IsOpen(c.Status))
            throw new BusinessException("Lớp đã kết thúc hoặc đã hủy, không thay đổi được.", StatusCodes.Status409Conflict, "CLASS_CLOSED");
        return c;
    }

    private async Task<ClassSession> LoadSession(int classId, int sessionId, CancellationToken ct) =>
        await db.ClassSessions.SingleOrDefaultAsync(s => s.SessionId == sessionId && s.ClassId == classId, ct)
        ?? throw new BusinessException("Không tìm thấy buổi học.", StatusCodes.Status404NotFound);

    private IQueryable<ClassSession> ActiveSessions(int classId) =>
        db.ClassSessions.Where(s => s.ClassId == classId && s.Status != SessionStatus.Cancelled);

    private IQueryable<SessionActivityRow> SessionActivities(int versionId) =>
        from a in db.LearningActivities
        join m in db.Modules on a.ModuleId equals m.ModuleId
        where a.CourseVersionId == versionId && a.ActivityType == ActivityTypes.Session
        orderby m.SortOrder, a.SortOrder
        select new SessionActivityRow { Activity = a, Module = m };

    private sealed class SessionActivityRow
    {
        public LearningActivity Activity { get; init; } = null!;
        public Module Module { get; init; } = null!;
    }

    /// <summary>
    /// Kiểm tra buổi học: hoạt động SESSION đúng phiên bản của lớp; GV thuộc danh sách GV lớp; giờ trong khoảng thời gian lớp,
    /// trong cùng một ngày; có phòng học hoặc link họp; không trùng giờ buổi khác của lớp hay lịch dạy khác của GV.
    /// </summary>
    private async Task<(DateTime Start, DateTime End)> ValidateSessionAsync(Class c, SessionRequest req, int? selfId, CancellationToken ct)
    {
        var start = ToUtcMinute(req.StartTime);
        var end = ToUtcMinute(req.EndTime);
        if (!await db.LearningActivities.AnyAsync(a => a.ActivityId == req.ActivityId && a.CourseVersionId == c.CourseVersionId
                                                      && a.ActivityType == ActivityTypes.Session, ct))
            throw new BusinessException("Hoạt động được chọn không phải buổi học của phiên bản khóa mà lớp đang dùng.");
        if (!await db.InstructorAssignments.AnyAsync(a => a.ClassId == c.ClassId && a.UserId == req.InstructorId, ct))
            throw new BusinessException("Giảng viên buổi học phải thuộc danh sách giảng viên của lớp.");
        if (ClassRules.ValidateSessionTime(c.StartDate, c.EndDate, start, end) is { } timeError) throw new BusinessException(timeError);
        if (string.IsNullOrWhiteSpace(req.Location) && string.IsNullOrWhiteSpace(req.MeetingUrl))
            throw new BusinessException("Nhập phòng học hoặc link họp trực tuyến.");
        if (Clean(req.MeetingUrl) is { } url
            && !(Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
            throw new BusinessException("Link họp phải là địa chỉ http(s) hợp lệ.");

        var sameClass = await ActiveSessions(c.ClassId)
            .Select(s => new SessionSlot(s.SessionId, s.InstructorId, s.StartTime, s.EndTime)).ToListAsync(ct);
        if (ClassRules.FirstOverlap(sameClass, selfId, start, end) is { } clash)
            throw new BusinessException($"Trùng giờ với buổi khác của lớp ({Local(clash.StartUtc)}).");
        var teacherBusy = await db.ClassSessions
            .Where(s => s.InstructorId == req.InstructorId && s.ClassId != c.ClassId && s.Status != SessionStatus.Cancelled
                        && s.StartTime < end && start < s.EndTime)
            .Select(s => new { s.StartTime, Code = db.Classes.Where(k => k.ClassId == s.ClassId).Select(k => k.Code).First() })
            .FirstOrDefaultAsync(ct);
        if (teacherBusy is not null)
            throw new BusinessException($"Giảng viên đã có lịch dạy lớp {teacherBusy.Code} lúc {Local(teacherBusy.StartTime)}.");
        return (start, end);
    }

    /// <summary>Tính lại Nháp ⇄ Đã lập lịch sau khi thay đổi buổi học (thay đổi chưa lưu vẫn được tính qua Local).</summary>
    private async Task RefreshScheduleStatusAsync(Class c, CancellationToken ct)
    {
        var required = await db.LearningActivities
            .Where(a => a.CourseVersionId == c.CourseVersionId && a.ActivityType == ActivityTypes.Session && a.IsRequired)
            .Select(a => a.ActivityId).ToListAsync(ct);
        await db.ClassSessions.Where(s => s.ClassId == c.ClassId).LoadAsync(ct);
        var scheduled = db.ClassSessions.Local
            .Where(s => s.ClassId == c.ClassId && s.Status != SessionStatus.Cancelled
                        && db.Entry(s).State != EntityState.Deleted)
            .Select(s => s.ActivityId);
        var next = ClassRules.ScheduleStatus(c.Status, required, scheduled);
        if (next == c.Status) return;
        audit.Log(next == ClassStatus.Scheduled ? "CLASS_SCHEDULED" : "CLASS_UNSCHEDULED", Entity, c.ClassId);
        c.Status = next;
    }

    /// <summary>Báo học viên đang học lớp và GV của buổi khi lịch thay đổi.</summary>
    private async Task NotifyScheduleAsync(Class c, ClassSession s, string title, CancellationToken ct, string? content = null)
    {
        var learners = await db.Enrollments.Where(e => e.ClassId == c.ClassId && EnrollmentStatus.Active.Contains(e.Status))
            .Select(e => e.UserId).ToListAsync(ct);
        notifier.Send(learners.Append(s.InstructorId), NotificationTypes.Schedule, title, content, NotificationRefs.Class, c.ClassId);
    }

    private async Task<Dictionary<int, ClassInstructorDto[]>> InstructorsOf(int[] classIds, CancellationToken ct) =>
        (await db.InstructorAssignments.Where(a => a.ClassId != null && classIds.Contains(a.ClassId.Value))
            .Join(db.Users, a => a.UserId, u => u.UserId, (a, u) => new { a.ClassId, u.UserId, u.FullName, u.Username, a.IsPrimary })
            .ToListAsync(ct))
        .GroupBy(x => x.ClassId!.Value)
        .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.IsPrimary).ThenBy(x => x.FullName)
            .Select(x => new ClassInstructorDto(x.UserId, x.FullName, x.Username, x.IsPrimary)).ToArray());

    private static DateTime ToUtcMinute(DateTime t)
    {
        var utc = t.Kind == DateTimeKind.Local ? t.ToUniversalTime() : DateTime.SpecifyKind(t, DateTimeKind.Utc);
        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, 0, DateTimeKind.Utc);
    }

    private static string Local(DateTime utc) => (utc + ClassRules.LocalOffset).ToString("HH:mm dd/MM/yyyy");

    private static string RequireReason(ReasonRequest req) =>
        string.IsNullOrWhiteSpace(req.Reason) ? throw new BusinessException("Nhập lý do.") : req.Reason.Trim();

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

/// <summary>
/// Tự chuyển lớp "Đã lập lịch" sang "Đang diễn ra" khi tới ngày bắt đầu (giờ Việt Nam). Chạy khi khởi động và mỗi giờ.
/// </summary>
public class ClassLifecycle(IServiceScopeFactory scopes, ILogger<ClassLifecycle> logger) : BackgroundService
{
    public static Task<int> AdvanceAsync(AppDbContext db, DateOnly today, CancellationToken ct) =>
        db.Classes.Where(c => c.Status == ClassStatus.Scheduled && c.StartDate <= today)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.Status, ClassStatus.InProgress), ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var n = await AdvanceAsync(db, ClassRules.Today(DateTime.UtcNow), stoppingToken);
                if (n > 0) logger.LogInformation("Đã chuyển {Count} lớp sang Đang diễn ra", n);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Không cập nhật được trạng thái lớp");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
