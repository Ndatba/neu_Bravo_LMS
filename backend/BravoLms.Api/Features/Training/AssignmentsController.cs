using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Training;

// ───────── tùy chọn cho trình giao học ─────────
public record OptionCourse(int CourseId, string Code, string Name, int CourseVersionId, int VersionNo);
public record OptionClass(int ClassId, string Code, string Name, int CourseId, string CourseCode, string CourseName,
    DateOnly StartDate, DateOnly EndDate, int? Capacity, int EnrolledCount, string Status);
public record OptionPathCourse(int CourseId, string Code, string Name, string DeliveryMode, bool IsRequired, bool AcceptPriorResult);
public record OptionPath(int LearningPathId, string Code, string Name, int? DefaultDurationDays, OptionPathCourse[] Courses);
public record AssignOptions(OptionCourse[] Courses, OptionClass[] Classes, OptionPath[] Paths);
/// <summary><c>ContentState</c> theo nội dung đang giao: <c>ASSIGNED</c> (đã giao chương trình), <c>LEARNING</c>, <c>PASSED</c> hoặc null = chưa có.</summary>
public record LearnerOption(int UserId, string EmployeeCode, string FullName, string Username, string? DepartmentName, string? PositionName, DateOnly? HireDate, string? ContentState);

/// <summary>Người khớp bộ lọc; <c>Total</c> lớn hơn số dòng khi vượt giới hạn trả về.</summary>
public record LearnerList(int Total, List<LearnerOption> Items);

/// <summary>
/// Bộ lọc chọn học viên. Các điều kiện kết hợp VÀ với nhau (thuộc phòng ban <b>và</b> giữ chức danh); nhiều giá trị trong một điều kiện là HOẶC.
/// Phòng ban gồm cả phòng ban trực thuộc.
/// </summary>
public class LearnerFilter
{
    public string? Q { get; set; }
    public int[]? DepartmentIds { get; set; }
    public int[]? PositionIds { get; set; }
    /// <summary>Nhân viên mới: vào làm trong số ngày gần đây (gồm người có ngày vào làm sắp tới). Người chưa khai ngày vào làm không khớp.</summary>
    [Range(1, 3650)] public int? HiredWithinDays { get; set; }
    /// <summary>Nội dung đang giao, để biết ai đã có.</summary>
    public int? CourseId { get; set; }
    public int? ClassId { get; set; }
    public int? LearningPathId { get; set; }
    /// <summary>Chỉ người chưa được giao, chưa học và chưa đạt nội dung đó.</summary>
    public bool WithoutContent { get; set; }
}

// ───────── giao học ─────────
public record ClassChoice(int CourseId, int ClassId);

/// <summary>
/// Đúng một trong <c>CourseId</c> (khóa Self-paced), <c>ClassId</c> (lớp Blended), <c>LearningPathId</c>.
/// Đối tượng <c>ALL</c>/<c>DEPARTMENT</c>/<c>POSITION</c>/<c>USER</c> được chốt thành danh sách nhân viên lúc giao (FR03-02).
/// </summary>
public record AssignRequest(
    int? CourseId, int? ClassId, int? LearningPathId,
    [Required] string TargetType, int[]? TargetIds,
    DateOnly? DueDate,
    ClassChoice[]? Classes);

public record PlanCourseDto(int CourseId, string Code, string Name, string DeliveryMode, bool IsRequired, bool AcceptPriorResult,
    int? ClassId, string? ClassCode, int? SeatsLeft, int NewCount);
public record PlanItemDto(int CourseId, string Situation, int? EnrollmentId, string? Note);
public record PlanUserDto(int UserId, string FullName, string Username, string? DepartmentName, string? SkipReason, PlanItemDto[] Items);
public record AssignPreview(string ContentType, string ContentLabel, string TargetLabel, DateOnly? DueDate,
    PlanCourseDto[] Courses, PlanUserDto[] Users, Dictionary<string, int> Summary, string[] Issues, string[] Warnings);
public record AssignResult(Guid BatchId, int AssignmentCount, int EnrollmentCount, int SharedCount, int RecognizedCount);

// ───────── mở đăng ký ─────────
public record OpenRequest(int? CourseId, int? ClassId, [Required] string TargetType, int[]? TargetIds,
    DateTime? OpenFrom, DateTime? OpenUntil);

// ───────── đợt giao/mở ─────────
public record BatchListItem(Guid BatchId, string Mode, string ContentType, int ContentId, string ContentCode, string ContentName,
    string? TargetLabel, int RowCount, int ActiveCount, DateOnly? DueDate, DateTime? OpenFrom, DateTime? OpenUntil,
    bool IsOpenNow, DateTime CreatedAt, string? CreatedByName)
{
    /// <summary>
    /// Trạng thái suy ra của đợt: giao học <c>ACTIVE</c>/<c>CANCELLED</c>; mở đăng ký <c>UPCOMING</c>/<c>OPEN</c>/<c>CLOSED</c>/<c>CANCELLED</c>.
    /// </summary>
    public string State { get; init; } = "";
    /// <summary>Mở đăng ký: số lượt tự đăng ký còn hợp lệ qua đợt này (AuditLogs <c>ENROLLMENT_SELF</c>).</summary>
    public int RegisteredCount { get; init; }
    /// <summary>Đợt của lớp: sức chứa và số chỗ đã dùng; null = không giới hạn hoặc không phải lớp.</summary>
    public int? Capacity { get; init; }
    public int? SeatsLeft { get; init; }
}
public record BatchEnrollmentDto(int EnrollmentId, string CourseCode, string? ClassCode, string Status, decimal ProgressPercent);
public record BatchRowDto(int TrainingAssignmentId, string TargetType, int? TargetId, string TargetName, string? DepartmentName,
    string Status, BatchEnrollmentDto[] Enrollments);
public record BatchDetail(BatchListItem Batch, BatchRowDto[] Rows);

public class BatchFilter
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Mode { get; set; }
    public string? Q { get; set; }
    /// <summary><c>COURSE</c>, <c>CLASS</c> hoặc <c>PATH</c>.</summary>
    public string? ContentType { get; set; }
    /// <summary>Trạng thái suy ra, xem <see cref="BatchListItem.State"/>.</summary>
    public string? State { get; set; }
    /// <summary>Ngày tạo đợt theo giờ Việt Nam, tính trọn hai đầu.</summary>
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

public record CancelBatchRequest([Required, MaxLength(500)] string Reason);

/// <summary>
/// FR03-02, FR03-05, FR03-09 — giao học (AD02) và mở tự đăng ký. Giao học đi qua hai bước: <c>preview</c> xét từng nhân viên
/// × từng khóa theo T1–T4 (BR-15, BR-16), rồi xác nhận (<c>POST /</c>) tính lại đúng kế hoạch đó trong một giao dịch.
/// </summary>
[ApiController]
[Route("api/assignments")]
[Authorize(Roles = RoleCodes.TrainingManager)]
public class AssignmentsController(AppDbContext db, AuditService audit, Notifier notifier, Reports.ReportService reports) : ControllerBase
{
    private const string Entity = "TrainingAssignment";
    private static readonly string[] EnrollableClassStatuses = [ClassStatus.Scheduled, ClassStatus.InProgress];

    /// <summary>Nội dung giao được: khóa Self-paced đã xuất bản, lớp đang nhận học viên, chương trình đang áp dụng.</summary>
    [HttpGet("options")]
    public async Task<AssignOptions> Options(CancellationToken ct)
    {
        var courses = await db.CourseVersions
            .Where(v => v.Status == VersionStatus.Published && v.Course!.Status == CourseStatus.Active
                        && v.Course.DeliveryMode == DeliveryModes.SelfPaced)
            .OrderBy(v => v.Course!.Code)
            .Select(v => new OptionCourse(v.CourseId, v.Course!.Code, v.Course.Name, v.CourseVersionId, v.VersionNo))
            .ToArrayAsync(ct);
        var classes = await db.Classes
            .Where(c => EnrollableClassStatuses.Contains(c.Status)
                        && db.Courses.Any(x => x.CourseId == c.CourseId && x.Status == CourseStatus.Active))
            .OrderBy(c => c.StartDate).ThenBy(c => c.Code)
            .Select(c => new OptionClass(c.ClassId, c.Code, c.Name, c.CourseId,
                db.Courses.Where(x => x.CourseId == c.CourseId).Select(x => x.Code).First(),
                db.Courses.Where(x => x.CourseId == c.CourseId).Select(x => x.Name).First(),
                c.StartDate, c.EndDate, c.Capacity, c.EnrolledCount, c.Status))
            .ToArrayAsync(ct);
        var paths = await db.LearningPaths.Where(p => p.Status == PathStatus.Active).OrderBy(p => p.Code)
            .Select(p => new { p.LearningPathId, p.Code, p.Name, p.DefaultDurationDays })
            .ToListAsync(ct);
        var pathIds = paths.Select(p => p.LearningPathId).ToArray();
        var pathCourses = await (from lpc in db.LearningPathCourses
                                 join c in db.Courses on lpc.CourseId equals c.CourseId
                                 where pathIds.Contains(lpc.LearningPathId)
                                 orderby lpc.SortOrder
                                 select new { lpc.LearningPathId, Item = new OptionPathCourse(c.CourseId, c.Code, c.Name, c.DeliveryMode, lpc.IsRequired, lpc.AcceptPriorResult) })
            .ToListAsync(ct);
        return new AssignOptions(courses, classes, paths.Select(p => new OptionPath(p.LearningPathId, p.Code, p.Name, p.DefaultDurationDays,
            pathCourses.Where(x => x.LearningPathId == p.LearningPathId).Select(x => x.Item).ToArray())).ToArray());
    }

    private const int MaxLearners = 2000;

    /// <summary>Nhân viên đang hoạt động (có vai trò Nhân viên) khớp bộ lọc, để QLĐT thêm bớt từng người trước khi giao.</summary>
    [HttpGet("learners")]
    public async Task<LearnerList> Learners([FromQuery] LearnerFilter f, CancellationToken ct)
    {
        var query = Learners();
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var kw = f.Q.Trim();
            query = query.Where(u => u.FullName.Contains(kw) || u.Username.Contains(kw) || u.EmployeeCode.Contains(kw));
        }
        if (f.DepartmentIds is { Length: > 0 }) query = await InDepartmentsAsync(query, f.DepartmentIds, ct);
        if (f.PositionIds is { Length: > 0 } positions) query = query.Where(u => u.PositionId != null && positions.Contains(u.PositionId.Value));

        if (f.HiredWithinDays is { } days)
        {
            var from = ClassRules.LocalDate(DateTime.UtcNow).AddDays(-days);
            query = query.Where(u => u.HireDate >= from);
        }

        var pathId = f.LearningPathId;
        var courseId = f.CourseId ?? (f.ClassId is { } k
            ? await db.Classes.Where(c => c.ClassId == k).Select(c => (int?)c.CourseId).SingleOrDefaultAsync(ct) : null);
        var rows = query.Select(u => new
        {
            User = u,
            State = pathId != null && db.TrainingAssignments.Any(t => t.Mode == AssignmentModes.Assign && t.Status == AssignmentStatus.Active
                                                                      && t.LearningPathId == pathId && t.TargetId == u.UserId) ? "ASSIGNED"
                : courseId != null && db.Enrollments.Any(e => e.UserId == u.UserId && e.CourseId == courseId
                                                              && EnrollmentStatus.Active.Contains(e.Status)) ? "LEARNING"
                : courseId != null && db.Enrollments.Any(e => e.UserId == u.UserId && e.CourseId == courseId
                                                              && e.Status == EnrollmentStatus.Completed) ? "PASSED" : null,
        });
        if (f.WithoutContent) rows = rows.Where(r => r.State == null);
        var total = await rows.CountAsync(ct);
        var items = await rows.OrderBy(r => r.User.Department!.Name).ThenBy(r => r.User.FullName).ThenBy(r => r.User.UserId).Take(MaxLearners)
            .Select(r => new LearnerOption(r.User.UserId, r.User.EmployeeCode, r.User.FullName, r.User.Username, r.User.Department!.Name,
                r.User.Position!.Name, r.User.HireDate, r.State))
            .ToListAsync(ct);
        return new LearnerList(total, items);
    }

    /// <summary>Xem trước: danh sách nhân viên được chốt và tình huống T1–T4 của từng khóa (FR03-09, AD02-A6).</summary>
    [HttpPost("preview")]
    public async Task<AssignPreview> Preview(AssignRequest req, CancellationToken ct) => (await BuildPlanAsync(req, ct)).ToDto();

    /// <summary>
    /// Xác nhận giao: mỗi nhân viên một dòng <c>TrainingAssignments</c> (chung <c>BatchId</c>), ghi danh mới cho T1/T4,
    /// giữ chỗ lớp bằng UPDATE có điều kiện trong cùng giao dịch, thông báo người được giao.
    /// </summary>
    [HttpPost]
    public async Task<AssignResult> Assign(AssignRequest req, CancellationToken ct)
    {
        var plan = await BuildPlanAsync(req, ct);
        if (plan.Issues.Count > 0)
            throw new BusinessException("Chưa giao được: " + plan.Issues[0], StatusCodes.Status422UnprocessableEntity, "ASSIGN_INVALID", plan.Issues);
        var users = plan.Users.Where(u => u.SkipReason is null).ToList();
        if (users.Count == 0) throw new BusinessException("Không còn nhân viên nào cần giao.", code: "ASSIGN_EMPTY");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Giữ chỗ lớp: chặn vượt sức chứa kể cả khi hai QLĐT giao cùng lúc (NFR-P03)
        foreach (var course in plan.Courses.Where(c => c.ClassId is not null && c.NewCount > 0))
        {
            var n = course.NewCount;
            var ok = await db.Classes
                .Where(c => c.ClassId == course.ClassId && EnrollableClassStatuses.Contains(c.Status)
                            && (c.Capacity == null || c.EnrolledCount + n <= c.Capacity))
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.EnrolledCount, c => c.EnrolledCount + n), ct);
            if (ok == 0)
                throw new BusinessException($"Lớp {course.ClassCode} không còn đủ chỗ hoặc đã ngừng nhận học viên; xem trước lại.",
                    StatusCodes.Status409Conflict, "CLASS_FULL");
        }

        var batch = Guid.NewGuid();
        var rows = users.ToDictionary(u => u.UserId, u => new TrainingAssignment
        {
            BatchId = batch, Mode = AssignmentModes.Assign,
            CourseVersionId = plan.ContentType == "COURSE" ? plan.Courses[0].CourseVersionId : null,
            ClassId = plan.ContentType == "CLASS" ? plan.Courses[0].ClassId : null,
            LearningPathId = plan.ContentType == "PATH" ? plan.ContentId : null,
            TargetType = TargetTypes.User, TargetId = u.UserId, TargetLabel = Cut(plan.TargetLabel, 200), DueDate = plan.DueDate,
        });
        db.TrainingAssignments.AddRange(rows.Values);
        await db.SaveChangesAsync(ct);

        var now = DateTime.UtcNow;
        var created = 0;
        foreach (var u in users)
        foreach (var item in u.Items.Where(i => AssignSituation.CreatesEnrollment(i.Situation)))
        {
            var course = plan.Courses.First(c => c.CourseId == item.CourseId);
            db.Enrollments.Add(new Enrollment
            {
                UserId = u.UserId, CourseId = course.CourseId, CourseVersionId = course.CourseVersionId!.Value, ClassId = course.ClassId,
                TrainingAssignmentId = rows[u.UserId].TrainingAssignmentId, Source = EnrollmentSources.Assigned,
                EnrolledAt = now, DueDate = EnrollmentRules.NewDueDate(plan.DueDate, course.ClassEndDate),
            });
            created++;
        }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new BusinessException("Có nhân viên vừa được ghi danh cùng khóa từ nơi khác; xem trước lại.",
                StatusCodes.Status409Conflict, "ENROLLMENT_EXISTS");
        }

        foreach (var u in users)
            notifier.Send([u.UserId], NotificationTypes.Assignment, $"Bạn được giao {plan.ContentLabel}",
                plan.DueDate is { } d ? $"Hạn hoàn thành: {d:dd/MM/yyyy}" : null, NotificationRefs.Assignment, rows[u.UserId].TrainingAssignmentId);
        var shared = users.Sum(u => u.Items.Count(i => i.Situation == AssignSituation.Shared));
        var recognized = users.Sum(u => u.Items.Count(i => i.Situation == AssignSituation.Recognized));
        audit.Log("ASSIGN_CREATE", Entity, rows.Values.First().TrainingAssignmentId,
            $"Giao {plan.ContentLabel} cho {plan.TargetLabel} ({users.Count} người)",
            new { batch, users = users.Count, created, shared, recognized, plan.DueDate });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new AssignResult(batch, users.Count, created, shared, recognized);
    }

    /// <summary>
    /// FR03-05 Mở tự đăng ký cho khóa Self-paced hoặc lớp Blended: mỗi đối tượng (toàn công ty/phòng ban/chức danh)
    /// một dòng <c>OPEN</c>. Chưa tạo ghi danh nào (AD02-A4); nhân viên đăng ký ở AD03.
    /// </summary>
    [HttpPost("open")]
    public async Task<BatchListItem> Open(OpenRequest req, CancellationToken ct)
    {
        if ((req.CourseId is null) == (req.ClassId is null)) throw new BusinessException("Chọn một khóa tự học trực tuyến hoặc một lớp học kết hợp.");
        if (req.TargetType == TargetTypes.User) throw new BusinessException("Mở đăng ký theo toàn công ty, phòng ban hoặc chức danh; giao cá nhân hãy dùng Giao học.");
        var now = DateTime.UtcNow;
        // cột datetime2(0) làm tròn lên giây — cắt trước để "mở từ bây giờ" có hiệu lực ngay
        var from = (req.OpenFrom ?? Clock.UtcNowSeconds()).ToUniversalTime();
        var until = req.OpenUntil?.ToUniversalTime();
        if (until is not null && until <= from) throw new BusinessException("Thời điểm đóng đăng ký phải sau thời điểm mở.");
        if (until is not null && until <= now) throw new BusinessException("Thời điểm đóng đăng ký đã qua.");

        int? versionId = null, classId = null;
        int contentCourseId;
        string label;
        if (req.CourseId is { } courseId)
        {
            var course = await PublishedSelfPacedAsync(courseId, ct);
            versionId = course.CourseVersionId;
            contentCourseId = courseId;
            label = "khóa ";
        }
        else
        {
            var c = await EnrollableClassAsync(req.ClassId!.Value, null, ct);
            classId = c.ClassId;
            contentCourseId = c.CourseId;
            label = $"lớp {c.Code} – khóa ";
        }
        label += await db.Courses.Where(x => x.CourseId == contentCourseId).Select(x => x.Code + " – " + x.Name).SingleAsync(ct);

        var targets = await TargetsAsync(req.TargetType, req.TargetIds, ct);
        var batch = Guid.NewGuid();
        var rows = targets.Select(t => new TrainingAssignment
        {
            BatchId = batch, Mode = AssignmentModes.Open, CourseVersionId = versionId, ClassId = classId,
            TargetType = req.TargetType, TargetId = t.Id, TargetLabel = Cut(t.Label, 200), OpenFrom = from, OpenUntil = until,
        }).ToList();
        db.TrainingAssignments.AddRange(rows);
        await db.SaveChangesAsync(ct);
        audit.Log("OPEN_CREATE", Entity, rows[0].TrainingAssignmentId,
            string.Join(", ", targets.Select(t => t.Label)), new { batch, versionId, classId, from, until });

        // Báo cho nhân viên thuộc đối tượng; bỏ qua người đang học hoặc đã đạt khóa này
        var enrolled = await db.Enrollments
            .Where(e => e.CourseId == contentCourseId && (EnrollmentStatus.Active.Contains(e.Status) || e.Status == EnrollmentStatus.Completed))
            .Select(e => e.UserId).ToListAsync(ct);
        var audience = (await LearnersOfAsync(req.TargetType, targets.Select(t => t.Id).ToArray(), ct)).Select(u => u.UserId).Except(enrolled);
        string Local(DateTime utc) => $"{utc + ClassRules.LocalOffset:HH:mm dd/MM/yyyy}";
        var window = string.Join(", ", new[] { from > now ? $"mở từ {Local(from)}" : null, until is { } end ? $"đăng ký trước {Local(end)}" : null }
            .Where(x => x is not null));
        notifier.Send(audience, NotificationTypes.Enrollment, $"Mở đăng ký {label}",
            window.Length > 0 ? char.ToUpper(window[0]) + window[1..] + "." : null, NotificationRefs.Catalog, contentCourseId);
        await db.SaveChangesAsync(ct);
        return (await BatchesQuery(b => b.BatchId == batch).ToListAsync(ct)).Select(ToItem).Single();
    }

    [HttpGet]
    public async Task<PagedResult<BatchListItem>> List([FromQuery] BatchFilter f, CancellationToken ct)
    {
        var query = BatchesQuery(b => f.Mode == null || b.Mode == f.Mode);
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var kw = f.Q.Trim();
            query = query.Where(b => b.ContentCode.Contains(kw) || b.ContentName.Contains(kw) || (b.TargetLabel != null && b.TargetLabel.Contains(kw)));
        }
        query = f.ContentType switch
        {
            "PATH" => query.Where(b => b.LearningPathId != null),
            "CLASS" => query.Where(b => b.ClassId != null),
            "COURSE" => query.Where(b => b.CourseVersionId != null),
            _ => query,
        };
        var now = DateTime.UtcNow;
        query = f.State switch
        {
            "CANCELLED" => query.Where(b => b.ActiveCount == 0),
            "ACTIVE" => query.Where(b => b.ActiveCount > 0),
            "UPCOMING" => query.Where(b => b.ActiveCount > 0 && b.OpenFrom > now),
            "CLOSED" => query.Where(b => b.ActiveCount > 0 && b.OpenUntil <= now),
            "OPEN" => query.Where(b => b.ActiveCount > 0 && (b.OpenFrom == null || b.OpenFrom <= now) && (b.OpenUntil == null || b.OpenUntil > now)),
            _ => query,
        };
        if (f.From is { } || f.To is { })
        {
            var (from, to) = Reports.ReportService.Period(f.From, f.To);
            if (from is { } a) query = query.Where(b => b.CreatedAt >= a);
            if (to is { } z) query = query.Where(b => b.CreatedAt < z);
        }
        var page = await query.OrderByDescending(b => b.CreatedAt).ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);
        return new PagedResult<BatchListItem>(await WithSeatsAsync(page.Items.ToList(), ct), page.Total, page.Page, page.PageSize);
    }

    /// <summary>Bổ sung số chỗ của lớp và số lượt đã tự đăng ký qua từng đợt mở.</summary>
    private async Task<List<BatchListItem>> WithSeatsAsync(List<BatchRow> rows, CancellationToken ct)
    {
        var classIds = rows.Where(r => r.ClassId != null).Select(r => r.ClassId!.Value).Distinct().ToArray();
        var seats = await db.Classes.Where(c => classIds.Contains(c.ClassId)).Select(c => new { c.ClassId, c.Capacity, c.EnrolledCount })
            .ToDictionaryAsync(c => c.ClassId, ct);
        var open = rows.Where(r => r.Mode == AssignmentModes.Open).Select(r => r.BatchId).ToHashSet();
        var registered = await reports.RegistrationsAsync(open, null, ct);
        return rows.Select(r =>
        {
            var s = r.ClassId is { } id ? seats.GetValueOrDefault(id) : null;
            return ToItem(r) with
            {
                RegisteredCount = registered.GetValueOrDefault(r.BatchId).Total, Capacity = s?.Capacity,
                SeatsLeft = s?.Capacity is { } cap ? Math.Max(0, cap - s.EnrolledCount) : null,
            };
        }).ToList();
    }

    /// <summary>Chi tiết một đợt: từng dòng giao (nhân viên hoặc nhóm đối tượng) và ghi danh do dòng đó tạo ra.</summary>
    [HttpGet("batches/{batchId:guid}")]
    public async Task<BatchDetail> Batch(Guid batchId, CancellationToken ct)
    {
        var head = (await WithSeatsAsync(await BatchesQuery(b => b.BatchId == batchId).ToListAsync(ct), ct)).SingleOrDefault()
                   ?? throw new BusinessException("Không tìm thấy đợt giao.", StatusCodes.Status404NotFound);
        var rows = await db.TrainingAssignments.Where(t => t.BatchId == batchId)
            .OrderBy(t => t.TrainingAssignmentId)
            .Select(t => new
            {
                t.TrainingAssignmentId, t.TargetType, t.TargetId, t.TargetLabel, t.Status,
                UserName = t.TargetType == TargetTypes.User ? db.Users.Where(u => u.UserId == t.TargetId).Select(u => u.FullName).FirstOrDefault() : null,
                Dept = t.TargetType == TargetTypes.User ? db.Users.Where(u => u.UserId == t.TargetId).Select(u => u.Department!.Name).FirstOrDefault() : null,
            })
            .ToListAsync(ct);
        var ids = rows.Select(r => r.TrainingAssignmentId).ToArray();
        var enrollments = await db.Enrollments.Where(e => e.TrainingAssignmentId != null && ids.Contains(e.TrainingAssignmentId.Value))
            .OrderBy(e => e.EnrollmentId)
            .Select(e => new
            {
                TaId = e.TrainingAssignmentId!.Value,
                Dto = new BatchEnrollmentDto(e.EnrollmentId, db.Courses.Where(c => c.CourseId == e.CourseId).Select(c => c.Code).First(),
                    db.Classes.Where(c => c.ClassId == e.ClassId).Select(c => c.Code).FirstOrDefault(), e.Status, e.ProgressPercent),
            })
            .ToListAsync(ct);
        return new BatchDetail(head, rows.Select(r => new BatchRowDto(r.TrainingAssignmentId, r.TargetType, r.TargetId,
            r.UserName ?? r.TargetLabel ?? "", r.Dept, r.Status,
            enrollments.Where(e => e.TaId == r.TrainingAssignmentId).Select(e => e.Dto).ToArray())).ToArray());
    }

    /// <summary>
    /// Hủy đợt (lý do bắt buộc, ghi AuditLogs): mở đăng ký thì đóng ngay; giao học thì hủy các ghi danh <b>chưa bắt đầu</b>
    /// do đợt này tạo (trả chỗ lớp). Ghi danh đã bắt đầu học giữ nguyên — muốn dừng thì hủy từng ghi danh.
    /// </summary>
    [HttpPost("batches/{batchId:guid}/cancel")]
    public async Task<IActionResult> CancelBatch(Guid batchId, CancelBatchRequest req, CancellationToken ct)
    {
        var rows = await db.TrainingAssignments.Where(t => t.BatchId == batchId && t.Status == AssignmentStatus.Active).ToListAsync(ct);
        if (rows.Count == 0) throw new BusinessException("Đợt này không còn dòng nào đang hiệu lực.", StatusCodes.Status409Conflict);
        var ids = rows.Select(r => r.TrainingAssignmentId).ToArray();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var notStarted = await db.Enrollments
            .Where(e => e.TrainingAssignmentId != null && ids.Contains(e.TrainingAssignmentId.Value) && e.Status == EnrollmentStatus.NotStarted)
            .ToListAsync(ct);
        foreach (var e in notStarted) e.Status = EnrollmentStatus.Cancelled;
        foreach (var g in notStarted.Where(e => e.ClassId is not null).GroupBy(e => e.ClassId!.Value))
        {
            var n = g.Count();
            await db.Classes.Where(c => c.ClassId == g.Key)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.EnrolledCount, c => c.EnrolledCount >= n ? c.EnrolledCount - n : 0), ct);
        }
        foreach (var r in rows) r.Status = AssignmentStatus.Cancelled;
        var assigned = rows.Where(r => r.Mode == AssignmentModes.Assign && r.TargetId is not null).Select(r => r.TargetId!.Value).ToList();
        if (assigned.Count > 0)
            notifier.Send(assigned, NotificationTypes.Assignment, "Một nhiệm vụ học được giao cho bạn đã bị hủy", req.Reason.Trim());
        audit.Log("ASSIGN_CANCEL", Entity, ids[0], req.Reason.Trim(), new { batchId, rows = rows.Count, cancelledEnrollments = notStarted.Count });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    // ───────── lập kế hoạch giao học ─────────

    private sealed class PlanCourse
    {
        public int CourseId;
        public string Code = "", Name = "", DeliveryMode = "";
        public bool IsRequired = true, AcceptPriorResult = true;
        public int? CourseVersionId, ClassId, SeatsLeft;
        public string? ClassCode;
        public DateOnly? ClassEndDate;
        public int NewCount;
    }

    private sealed class PlanUser
    {
        public int UserId;
        public string FullName = "", Username = "";
        public string? DepartmentName, SkipReason;
        public List<PlanItemDto> Items = [];
    }

    private sealed class Plan
    {
        public string ContentType = "";
        public int ContentId;
        public string ContentLabel = "", TargetLabel = "";
        public DateOnly? DueDate;
        public List<PlanCourse> Courses = [];
        public List<PlanUser> Users = [];
        public List<string> Issues = [], Warnings = [];

        public AssignPreview ToDto()
        {
            var active = Users.Where(u => u.SkipReason is null).SelectMany(u => u.Items).ToList();
            var summary = new[] { AssignSituation.New, AssignSituation.Shared, AssignSituation.Recognized, AssignSituation.Retake, AssignSituation.Skipped }
                .ToDictionary(s => s, s => active.Count(i => i.Situation == s));
            summary["USERS"] = Users.Count(u => u.SkipReason is null);
            summary["SKIPPED_USERS"] = Users.Count(u => u.SkipReason is not null);
            return new AssignPreview(ContentType, ContentLabel, TargetLabel, DueDate,
                Courses.Select(c => new PlanCourseDto(c.CourseId, c.Code, c.Name, c.DeliveryMode, c.IsRequired, c.AcceptPriorResult,
                    c.ClassId, c.ClassCode, c.SeatsLeft, c.NewCount)).ToArray(),
                Users.Select(u => new PlanUserDto(u.UserId, u.FullName, u.Username, u.DepartmentName, u.SkipReason, u.Items.ToArray())).ToArray(),
                summary, Issues.ToArray(), Warnings.ToArray());
        }
    }

    private async Task<Plan> BuildPlanAsync(AssignRequest req, CancellationToken ct)
    {
        var chosen = new[] { req.CourseId, req.ClassId, req.LearningPathId }.Count(x => x is not null);
        if (chosen != 1) throw new BusinessException("Chọn đúng một nội dung: khóa tự học trực tuyến, lớp học kết hợp hoặc chương trình.");
        var today = ClassRules.Today(DateTime.UtcNow);
        var plan = new Plan();

        if (req.CourseId is { } courseId)
        {
            var v = await PublishedSelfPacedAsync(courseId, ct);
            plan.ContentType = "COURSE";
            plan.ContentId = courseId;
            plan.ContentLabel = $"khóa {v.Code} – {v.Name}";
            plan.Courses.Add(new PlanCourse { CourseId = courseId, Code = v.Code, Name = v.Name, DeliveryMode = DeliveryModes.SelfPaced, CourseVersionId = v.CourseVersionId });
        }
        else if (req.ClassId is { } classId)
        {
            var c = await EnrollableClassAsync(classId, null, ct);
            var course = await db.Courses.Where(x => x.CourseId == c.CourseId).Select(x => new { x.Code, x.Name }).SingleAsync(ct);
            plan.ContentType = "CLASS";
            plan.ContentId = classId;
            plan.ContentLabel = $"lớp {c.Code} – {c.Name}";
            plan.Courses.Add(ClassCourse(c.CourseId, course.Code, course.Name, c));
        }
        else
        {
            var pathId = req.LearningPathId!.Value;
            var path = await db.LearningPaths.SingleOrDefaultAsync(p => p.LearningPathId == pathId, ct)
                       ?? throw new BusinessException("Không tìm thấy chương trình.", StatusCodes.Status404NotFound);
            if (path.Status != PathStatus.Active) throw new BusinessException("Chỉ giao được chương trình đang áp dụng.", code: "PATH_NOT_ACTIVE");
            plan.ContentType = "PATH";
            plan.ContentId = pathId;
            plan.ContentLabel = $"chương trình {path.Code} – {path.Name}";
            if (req.DueDate is null && path.DefaultDurationDays is { } days) req = req with { DueDate = today.AddDays(days) };

            var items = await (from lpc in db.LearningPathCourses
                               join c in db.Courses on lpc.CourseId equals c.CourseId
                               where lpc.LearningPathId == pathId
                               orderby lpc.SortOrder
                               select new
                               {
                                   c.CourseId, c.Code, c.Name, c.DeliveryMode, CourseStatus = c.Status, lpc.IsRequired, lpc.AcceptPriorResult,
                                   PublishedVersionId = db.CourseVersions.Where(v => v.CourseId == c.CourseId && v.Status == VersionStatus.Published)
                                       .Select(v => (int?)v.CourseVersionId).FirstOrDefault(),
                               }).ToListAsync(ct);
            var issues = PathRules.ActivationIssues(items.Select(i => new PathCourseFacts(i.Code, i.CourseStatus, i.PublishedVersionId is not null, i.IsRequired)).ToList());
            plan.Issues.AddRange(issues);
            var choices = (req.Classes ?? []).GroupBy(x => x.CourseId).ToDictionary(g => g.Key, g => g.Last().ClassId);
            foreach (var i in items)
            {
                if (i.DeliveryMode == DeliveryModes.SelfPaced)
                {
                    plan.Courses.Add(new PlanCourse { CourseId = i.CourseId, Code = i.Code, Name = i.Name, DeliveryMode = i.DeliveryMode,
                        IsRequired = i.IsRequired, AcceptPriorResult = i.AcceptPriorResult, CourseVersionId = i.PublishedVersionId });
                    continue;
                }
                if (choices.TryGetValue(i.CourseId, out var cid))
                {
                    var c = await EnrollableClassAsync(cid, i.CourseId, ct);
                    var pc = ClassCourse(i.CourseId, i.Code, i.Name, c);
                    pc.IsRequired = i.IsRequired;
                    pc.AcceptPriorResult = i.AcceptPriorResult;
                    plan.Courses.Add(pc);
                }
                else
                {
                    if (i.IsRequired) plan.Issues.Add($"Chọn lớp cho khóa đào tạo kết hợp {i.Code}.");
                    plan.Courses.Add(new PlanCourse { CourseId = i.CourseId, Code = i.Code, Name = i.Name, DeliveryMode = i.DeliveryMode,
                        IsRequired = i.IsRequired, AcceptPriorResult = i.AcceptPriorResult });
                }
            }
        }

        if (req.DueDate is { } due && due < today) throw new BusinessException("Hạn hoàn thành đã qua.");
        plan.DueDate = req.DueDate;

        // Chốt danh sách nhân viên tại thời điểm giao (S-10)
        var targets = await TargetsAsync(req.TargetType, req.TargetIds, ct);
        plan.TargetLabel = req.TargetType == TargetTypes.User && targets.Count > 3
            ? $"{targets.Count} nhân viên"
            : string.Join(", ", targets.Select(t => t.Label));
        var learners = await LearnersOfAsync(req.TargetType, targets.Select(t => t.Id).ToArray(), ct);
        // Chọn từng người: ghi kèm phòng ban để nhận ra đợt giao trong danh sách
        if (req.TargetType == TargetTypes.User && learners.Count > 3
            && learners.Select(l => l.DepartmentName).Distinct().ToList() is { Count: <= 2 } names)
            plan.TargetLabel += " – " + string.Join(", ", names);
        if (learners.Count == 0) plan.Issues.Add("Không có nhân viên đang hoạt động nào thuộc đối tượng đã chọn.");

        var userIds = learners.Select(l => l.UserId).ToArray();
        var courseIds = plan.Courses.Select(c => c.CourseId).ToArray();
        var existing = await db.Enrollments.Where(e => userIds.Contains(e.UserId) && courseIds.Contains(e.CourseId))
            .Select(e => new { e.UserId, e.CourseId, Fact = new EnrollmentFact(e.EnrollmentId, e.Status, e.Result, e.CompletedAt, e.DueDate), e.ClassId })
            .ToListAsync(ct);
        var existingClassIds = existing.Where(x => x.ClassId != null).Select(x => x.ClassId!.Value).Distinct().ToArray();
        var classCodes = await db.Classes.Where(c => existingClassIds.Contains(c.ClassId))
            .ToDictionaryAsync(c => c.ClassId, c => c.Code, ct);
        var alreadyOnPath = plan.ContentType == "PATH"
            ? (await db.TrainingAssignments.Where(t => t.Mode == AssignmentModes.Assign && t.Status == AssignmentStatus.Active
                                                       && t.LearningPathId == plan.ContentId && t.TargetId != null && userIds.Contains(t.TargetId.Value))
                .Select(t => t.TargetId!.Value).ToListAsync(ct)).ToHashSet()
            : [];

        var lateWarned = 0;
        foreach (var l in learners)
        {
            var pu = new PlanUser { UserId = l.UserId, FullName = l.FullName, Username = l.Username, DepartmentName = l.DepartmentName };
            plan.Users.Add(pu);
            if (alreadyOnPath.Contains(l.UserId))
            {
                pu.SkipReason = "Đã được giao chương trình này";
                continue;
            }
            foreach (var c in plan.Courses)
            {
                var mine = existing.Where(x => x.UserId == l.UserId && x.CourseId == c.CourseId).ToList();
                var r = EnrollmentRules.Classify(mine.Select(x => x.Fact).ToList(), c.AcceptPriorResult);
                string? note = null;
                if (r.Situation == AssignSituation.Shared)
                {
                    var e = mine.First(x => x.Fact.EnrollmentId == r.EnrollmentId);
                    note = e.ClassId is { } k && k != c.ClassId ? $"Đang học lớp {classCodes.GetValueOrDefault(k)}" : "Đang học";
                    if (e.Fact.DueDate is { } d) note += $", hạn {d:dd/MM/yyyy}";
                    if (EnrollmentRules.DueLaterThan(e.Fact.DueDate, plan.DueDate)) lateWarned++;
                }
                else if (r.Situation == AssignSituation.Recognized)
                {
                    var e = mine.First(x => x.Fact.EnrollmentId == r.EnrollmentId);
                    note = $"Đã Đạt ngày {ClassRules.LocalDate(e.Fact.CompletedAt!.Value):dd/MM/yyyy}";
                }
                else if (c.CourseVersionId is null)
                {
                    r = new SituationResult(AssignSituation.Skipped);
                    note = "Khóa tự chọn chưa chọn lớp — nhân viên tự đăng ký sau";
                }
                else if (r.Situation == AssignSituation.Retake) note = "Học lại (lần trước không đạt/đã hủy)";
                if (AssignSituation.CreatesEnrollment(r.Situation)) c.NewCount++;
                pu.Items.Add(new PlanItemDto(c.CourseId, r.Situation, r.EnrollmentId, note));
            }
        }

        foreach (var c in plan.Courses.Where(c => c.SeatsLeft is not null && c.NewCount > c.SeatsLeft))
            plan.Issues.Add($"Lớp {c.ClassCode} còn {c.SeatsLeft} chỗ, cần {c.NewCount}.");
        if (lateWarned > 0)
            plan.Warnings.Add($"{lateWarned} ghi danh dùng chung có hạn muộn hơn hạn giao (hoặc không có hạn); hạn ghi danh giữ nguyên, có thể rút ngắn ở danh sách ghi danh.");
        if (plan.Users.Count(u => u.SkipReason is not null) is var skipped and > 0)
            plan.Warnings.Add($"{skipped} nhân viên đã được giao chương trình này, sẽ bỏ qua.");
        return plan;
    }

    private static PlanCourse ClassCourse(int courseId, string code, string name, Class c) => new()
    {
        CourseId = courseId, Code = code, Name = name, DeliveryMode = DeliveryModes.Blended,
        CourseVersionId = c.CourseVersionId, ClassId = c.ClassId, ClassCode = c.Code, ClassEndDate = c.EndDate,
        SeatsLeft = c.Capacity is { } cap ? Math.Max(0, cap - c.EnrolledCount) : null,
    };

    private async Task<(int CourseVersionId, string Code, string Name)> PublishedSelfPacedAsync(int courseId, CancellationToken ct)
    {
        var course = await db.Courses.SingleOrDefaultAsync(c => c.CourseId == courseId, ct)
                     ?? throw new BusinessException("Không tìm thấy khóa đào tạo.", StatusCodes.Status404NotFound);
        if (course.DeliveryMode != DeliveryModes.SelfPaced)
            throw new BusinessException("Khóa đào tạo kết hợp được giao/mở qua một lớp cụ thể (BR-02).", code: "NOT_SELF_PACED");
        if (course.Status != CourseStatus.Active) throw new BusinessException($"Khóa {course.Code} đã ngừng hoạt động.", code: "COURSE_ARCHIVED");
        var versionId = await db.CourseVersions.Where(v => v.CourseId == courseId && v.Status == VersionStatus.Published)
                            .Select(v => (int?)v.CourseVersionId).FirstOrDefaultAsync(ct)
                        ?? throw new BusinessException($"Khóa {course.Code} chưa có phiên bản xuất bản (BR-01).", code: "VERSION_NOT_PUBLISHED");
        return (versionId, course.Code, course.Name);
    }

    private async Task<Class> EnrollableClassAsync(int classId, int? expectedCourseId, CancellationToken ct)
    {
        var c = await db.Classes.AsNoTracking().SingleOrDefaultAsync(x => x.ClassId == classId, ct)
                ?? throw new BusinessException("Không tìm thấy lớp.", StatusCodes.Status404NotFound);
        if (expectedCourseId is not null && c.CourseId != expectedCourseId)
            throw new BusinessException($"Lớp {c.Code} không thuộc khóa đào tạo tương ứng.");
        if (!EnrollableClassStatuses.Contains(c.Status))
            throw new BusinessException($"Lớp {c.Code} chưa lập lịch xong hoặc đã kết thúc/hủy, chưa nhận học viên.", code: "CLASS_NOT_OPEN");
        if (!await db.Courses.AnyAsync(x => x.CourseId == c.CourseId && x.Status == CourseStatus.Active, ct))
            throw new BusinessException("Khóa đào tạo của lớp đã ngừng hoạt động.", code: "COURSE_ARCHIVED");
        return c;
    }

    private sealed record Target(int? Id, string Label);

    private async Task<List<Target>> TargetsAsync(string type, int[]? ids, CancellationToken ct)
    {
        ids = (ids ?? []).Distinct().ToArray();
        switch (type)
        {
            case TargetTypes.All_:
                return [new Target(null, "Toàn công ty")];
            case TargetTypes.Department:
            {
                var found = await db.Departments.Where(d => ids.Contains(d.DepartmentId) && d.IsActive)
                    .OrderBy(d => d.Name).Select(d => new Target(d.DepartmentId, d.Name)).ToListAsync(ct);
                return found.Count > 0 && found.Count == ids.Length ? found : throw new BusinessException("Chọn ít nhất một phòng ban đang hoạt động.");
            }
            case TargetTypes.Position:
            {
                var found = await db.Positions.Where(p => ids.Contains(p.PositionId) && p.IsActive)
                    .OrderBy(p => p.Name).Select(p => new Target(p.PositionId, "Chức danh " + p.Name)).ToListAsync(ct);
                return found.Count > 0 && found.Count == ids.Length ? found : throw new BusinessException("Chọn ít nhất một chức danh đang dùng.");
            }
            case TargetTypes.User:
            {
                if (ids.Length == 0) throw new BusinessException("Chọn ít nhất một nhân viên.");
                var found = await Learners().Where(u => ids.Contains(u.UserId)).OrderBy(u => u.FullName)
                    .Select(u => new Target(u.UserId, u.FullName)).ToListAsync(ct);
                return found.Count == ids.Length ? found : throw new BusinessException("Có tài khoản không phải nhân viên đang hoạt động.");
            }
            default:
                throw new BusinessException("Đối tượng không hợp lệ.");
        }
    }

    private sealed record Learner(int UserId, string FullName, string Username, string? DepartmentName);

    private async Task<List<Learner>> LearnersOfAsync(string type, int?[] targetIds, CancellationToken ct)
    {
        var ids = targetIds.Where(i => i is not null).Select(i => i!.Value).ToArray();
        var query = Learners();
        switch (type)
        {
            case TargetTypes.Department:
                query = await InDepartmentsAsync(query, ids, ct);
                break;
            case TargetTypes.Position:
                query = query.Where(u => u.PositionId != null && ids.Contains(u.PositionId.Value));
                break;
            case TargetTypes.User:
                query = query.Where(u => ids.Contains(u.UserId));
                break;
        }
        return await query.OrderBy(u => u.Department!.Name).ThenBy(u => u.FullName)
            .Select(u => new Learner(u.UserId, u.FullName, u.Username, u.Department!.Name)).ToListAsync(ct);
    }

    /// <summary>Thuộc các phòng ban đã chọn, gồm cả phòng ban trực thuộc.</summary>
    private async Task<IQueryable<User>> InDepartmentsAsync(IQueryable<User> query, int[] ids, CancellationToken ct)
    {
        var parentOf = await db.Departments.ToDictionaryAsync(d => d.DepartmentId, d => d.ParentId, ct);
        var depts = OrgRules.WithDescendants(parentOf, ids).ToArray();
        return query.Where(u => depts.Contains(u.DepartmentId));
    }

    /// <summary>Người học: tài khoản đang hoạt động có vai trò Nhân viên.</summary>
    private IQueryable<User> Learners() =>
        db.Users.Where(u => u.Status == UserStatus.Active && u.Roles.Any(r => r.RoleCode == RoleCodes.Employee));

    // ───────── đợt giao ─────────

    private sealed class BatchRow
    {
        public Guid BatchId { get; set; }
        public string Mode { get; set; } = "";
        public int? CourseVersionId { get; set; }
        public int? ClassId { get; set; }
        public int? LearningPathId { get; set; }
        public string ContentCode { get; set; } = "";
        public string ContentName { get; set; } = "";
        public string? TargetLabel { get; set; }
        public int RowCount { get; set; }
        public int ActiveCount { get; set; }
        public DateOnly? DueDate { get; set; }
        public DateTime? OpenFrom { get; set; }
        public DateTime? OpenUntil { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? CreatedBy { get; set; }
        public string? CreatedByName { get; set; }
    }

    private IQueryable<BatchRow> BatchesQuery(System.Linq.Expressions.Expression<Func<TrainingAssignment, bool>> filter) =>
        from g in db.TrainingAssignments.Where(filter).GroupBy(t => t.BatchId)
            .Select(grp => new
            {
                BatchId = grp.Key, FirstId = grp.Min(t => t.TrainingAssignmentId), RowCount = grp.Count(),
                ActiveCount = grp.Count(t => t.Status == AssignmentStatus.Active),
            })
        join first in db.TrainingAssignments on g.FirstId equals first.TrainingAssignmentId
        select new BatchRow
        {
            BatchId = g.BatchId, Mode = first.Mode, CourseVersionId = first.CourseVersionId, ClassId = first.ClassId, LearningPathId = first.LearningPathId,
            ContentCode = first.LearningPathId != null
                ? db.LearningPaths.Where(p => p.LearningPathId == first.LearningPathId).Select(p => p.Code).First()
                : first.ClassId != null
                    ? db.Classes.Where(c => c.ClassId == first.ClassId).Select(c => c.Code).First()
                    : db.CourseVersions.Where(v => v.CourseVersionId == first.CourseVersionId).Select(v => v.Course!.Code).First(),
            ContentName = first.LearningPathId != null
                ? db.LearningPaths.Where(p => p.LearningPathId == first.LearningPathId).Select(p => p.Name).First()
                : first.ClassId != null
                    ? db.Classes.Where(c => c.ClassId == first.ClassId).Select(c => c.Name).First()
                    : db.CourseVersions.Where(v => v.CourseVersionId == first.CourseVersionId).Select(v => v.Course!.Name).First(),
            TargetLabel = first.TargetLabel, RowCount = g.RowCount, ActiveCount = g.ActiveCount,
            DueDate = first.DueDate, OpenFrom = first.OpenFrom, OpenUntil = first.OpenUntil, CreatedAt = first.CreatedAt, CreatedBy = first.CreatedBy,
            CreatedByName = db.Users.Where(u => u.UserId == first.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
        };

    private static BatchListItem ToItem(BatchRow b)
    {
        var (type, id) = b.LearningPathId is { } p ? ("PATH", p) : b.ClassId is { } c ? ("CLASS", c) : ("COURSE", b.CourseVersionId!.Value);
        var openNow = b.Mode == AssignmentModes.Open && b.ActiveCount > 0 && EnrollmentRules.IsOpenAt(b.OpenFrom, b.OpenUntil, DateTime.UtcNow);
        var label = b.Mode == AssignmentModes.Open && b.RowCount > 1 ? b.TargetLabel + $" (+{b.RowCount - 1})" : b.TargetLabel;
        return new BatchListItem(b.BatchId, b.Mode, type, id, b.ContentCode, b.ContentName, label, b.RowCount, b.ActiveCount,
            b.DueDate, b.OpenFrom, b.OpenUntil, openNow, b.CreatedAt, b.CreatedByName)
        {
            State = EnrollmentRules.BatchState(b.Mode, b.ActiveCount, b.OpenFrom, b.OpenUntil, DateTime.UtcNow),
        };
    }

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
