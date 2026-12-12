using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Reports;

/// <summary>
/// F06 Báo cáo (S11): dashboard KPI, báo cáo triển khai (FR06-01), kết quả (FR06-02), phòng ban và chương trình (FR06-03),
/// lớp phụ trách (FR06-04 — GV chỉ lớp được phân công), hồ sơ đào tạo (FR06-05) và xuất XLSX theo đúng bộ lọc (FR06-06).
/// Mỗi lần xuất ghi AuditLogs <c>REPORT_EXPORT</c> kèm bộ lọc.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController(AppDbContext db, ReportService reports, ScopeService scope, AuditService audit) : ControllerBase
{
    // ───────── Dashboard ─────────

    [HttpGet("dashboard")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<DashboardView> Dashboard([FromQuery] ReportFilter f, CancellationToken ct) => reports.DashboardAsync(f, ct);

    // ───────── FR06-01 ─────────

    [HttpGet("deployment")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<DeploymentReport> Deployment([FromQuery] ReportFilter f, CancellationToken ct) => reports.DeploymentAsync(f, ct);

    [HttpGet("deployment/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> ExportDeployment([FromQuery] ReportFilter f, CancellationToken ct)
    {
        var r = await reports.DeploymentAsync(f, ct);
        XlsxColumn<DeploymentRow>[] cols =
        [
            new("Mã khóa", x => x.CourseCode, Width: 14), new("Tên khóa", x => x.CourseName, Width: 36),
            new("Hình thức", x => x.DeliveryMode == "" ? null : ReportRules.ModeLabel(x.DeliveryMode)), new("Lớp", x => x.ClassCode),
            new("Số người học", x => x.Learners), new("Lượt ghi danh hợp lệ", x => x.Total), new("Chưa bắt đầu", x => x.NotStarted),
            new("Đang học", x => x.InProgress), new("Hoàn thành", x => x.Completed), new("Đã chốt — chưa đạt", x => x.Closed),
            new("Quá hạn", x => x.Overdue), new("Rút/Hủy (không tính)", x => x.Excluded),
            new("Tỷ lệ hoàn thành (%)", x => x.CompletionRate, XlsxExport.PercentFormat),
            new("Tỷ lệ quá hạn (%)", x => x.OverdueRate, XlsxExport.PercentFormat),
        ];
        return await ExportAsync("bao-cao-trien-khai", "Báo cáo triển khai đào tạo", f, cols, r.Rows.Append(r.Totals), ct);
    }

    /// <summary>Xuất chi tiết từng ghi danh theo bộ lọc (tối đa <see cref="ReportRules.MaxExportRows"/> dòng).</summary>
    [HttpGet("enrollments/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> ExportEnrollments([FromQuery] ReportFilter f, CancellationToken ct)
    {
        var rows = await reports.EnrollmentDetailsAsync(f, ct);
        XlsxColumn<EnrollmentDetailRow>[] cols =
        [
            new("Mã ghi danh", x => x.EnrollmentId), new("Mã NV", x => x.EmployeeCode), new("Họ tên", x => x.FullName, Width: 26),
            new("Phòng ban", x => x.DepartmentName, Width: 24), new("Chức danh", x => x.PositionName, Width: 20),
            new("Mã khóa", x => x.CourseCode), new("Tên khóa", x => x.CourseName, Width: 32), new("Hình thức", x => ReportRules.ModeLabel(x.DeliveryMode)),
            new("Phiên bản", x => x.VersionNo), new("Lớp", x => x.ClassCode), new("Nguồn", x => x.SourceLabel, Width: 22),
            new("Ngày ghi danh", x => x.EnrolledAt, XlsxExport.DateTimeFormat, 17), new("Bắt đầu học", x => x.StartedAt, XlsxExport.DateTimeFormat, 17),
            new("Hạn hoàn thành", x => x.DueDate, XlsxExport.DateFormat), new("Trạng thái", x => ReportRules.StatusLabel(x.Status), Width: 20),
            new("Tiến độ (%)", x => x.ProgressPercent, XlsxExport.PercentFormat), new("Ngày hoàn thành", x => x.CompletedAt, XlsxExport.DateTimeFormat, 17),
            new("Kết quả", x => ReportRules.ResultLabel(x.Result)), new("Điểm", x => x.FinalScore, XlsxExport.ScoreFormat), new("Quá hạn", x => x.IsOverdue),
        ];
        return await ExportAsync("chi-tiet-ghi-danh", "Chi tiết ghi danh", f, cols, rows, ct);
    }

    // ───────── FR06-02 ─────────

    [HttpGet("results")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<ResultReport> Results([FromQuery] ReportFilter f, CancellationToken ct) => reports.ResultsAsync(f, ct);

    [HttpGet("results/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> ExportResults([FromQuery] ReportFilter f, CancellationToken ct)
    {
        var r = await reports.ResultsAsync(f, ct);
        return await ExportAsync("bao-cao-ket-qua", "Báo cáo kết quả học tập", f, ResultColumns, r.Rows.Append(r.Totals), ct);
    }

    private static readonly XlsxColumn<ResultRow>[] ResultColumns =
    [
        new("Mã khóa", x => x.CourseCode, Width: 14), new("Tên khóa", x => x.CourseName, Width: 36),
        new("Hình thức", x => x.DeliveryMode == "" ? null : ReportRules.ModeLabel(x.DeliveryMode)),
        new("Lượt ghi danh hợp lệ", x => x.Total), new("Hoàn thành", x => x.Completed), new("Đã có kết quả", x => x.Evaluated),
        new("Đạt", x => x.Passed), new("Không đạt", x => x.Failed), new("Điểm TB", x => x.AverageScore, XlsxExport.ScoreFormat),
        new("Tỷ lệ hoàn thành (%)", x => x.CompletionRate, XlsxExport.PercentFormat),
        new("Tỷ lệ đạt (%)", x => x.PassRate, XlsxExport.PercentFormat),
    ];

    /// <summary>QLĐT mọi khóa; GV chỉ khóa Self-paced được phân công nội dung (khóa Blended xem theo lớp được phân công).</summary>
    [HttpGet("results/courses/{courseId:int}")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    public async Task<CourseResultDetail> CourseResult(int courseId, [FromQuery] ReportFilter f, CancellationToken ct)
    {
        await scope.EnsureCanManageCourseAsync(courseId, ct);
        if (!scope.IsTrainingManager && !await db.Courses.AnyAsync(c => c.CourseId == courseId && c.DeliveryMode == DeliveryModes.SelfPaced, ct))
            throw ScopeService.Forbidden();
        return await reports.CourseResultAsync(courseId, f, ct);
    }

    /// <summary>Khóa Self-paced phụ trách (GV-08): tiến độ, kết quả theo khóa. Không có xuất Excel cho GV (xuất tổng hợp là của QLĐT).</summary>
    [HttpGet("self-paced")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    public Task<SelfPacedReport> SelfPaced([FromQuery] SelfPacedFilter f, CancellationToken ct)
    {
        var courses = db.Courses.AsQueryable();
        if (!scope.IsTrainingManager)
        {
            var uid = scope.UserId;
            courses = courses.Where(c => db.InstructorAssignments.Any(a => a.UserId == uid && a.CourseId == c.CourseId));
        }
        return reports.SelfPacedAsync(courses, f, ct);
    }

    [HttpGet("results/courses/{courseId:int}/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> ExportCourseResult(int courseId, [FromQuery] ReportFilter f, CancellationToken ct)
    {
        var r = await reports.CourseResultAsync(courseId, f, ct);
        XlsxColumn<CourseResultLearner>[] cols =
        [
            new("Mã NV", x => x.EmployeeCode), new("Họ tên", x => x.FullName, Width: 26), new("Phòng ban", x => x.DepartmentName, Width: 24),
            new("Phiên bản", x => x.VersionNo), new("Lớp", x => x.ClassCode), new("Trạng thái", x => ReportRules.StatusLabel(x.Status), Width: 20),
            new("Tiến độ (%)", x => x.ProgressPercent, XlsxExport.PercentFormat), new("Kết quả", x => ReportRules.ResultLabel(x.Result)),
            new("Điểm", x => x.FinalScore, XlsxExport.ScoreFormat), new("Ngày hoàn thành", x => x.CompletedAt, XlsxExport.DateTimeFormat, 17),
            new("Quá hạn", x => x.IsOverdue),
        ];
        return await ExportAsync($"ket-qua-{r.CourseCode}", $"Kết quả học tập khóa {r.CourseCode} — {r.CourseName}", f, cols, r.Learners, ct);
    }

    // ───────── FR06-03 ─────────

    [HttpGet("departments")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<DepartmentReport> Departments([FromQuery] ReportFilter f, CancellationToken ct) => reports.DepartmentsAsync(f, ct);

    [HttpGet("departments/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> ExportDepartments([FromQuery] ReportFilter f, CancellationToken ct)
    {
        var r = await reports.DepartmentsAsync(f, ct);
        XlsxColumn<DepartmentRow>[] cols =
        [
            new("Mã phòng ban", x => x.DepartmentCode), new("Phòng ban", x => x.DepartmentName, Width: 30), new("Số người học", x => x.Learners),
            new("Lượt ghi danh hợp lệ", x => x.Total), new("Hoàn thành khóa", x => x.Completed), new("Quá hạn", x => x.Overdue),
            new("Tỷ lệ hoàn thành khóa (%)", x => x.CompletionRate, XlsxExport.PercentFormat),
            new("Lượt giao chương trình", x => x.PathAssigned), new("Hoàn thành chương trình", x => x.PathCompleted),
            new("Chương trình quá hạn", x => x.PathOverdue),
            new("Tỷ lệ hoàn thành chương trình (%)", x => x.PathCompletionRate, XlsxExport.PercentFormat),
        ];
        return await ExportAsync("bao-cao-phong-ban", "Báo cáo đào tạo theo phòng ban", f, cols, r.Rows.Append(r.Totals), ct);
    }

    [HttpGet("paths")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<PathReport> Paths([FromQuery] ReportFilter f, CancellationToken ct) => reports.PathsAsync(f, ct);

    [HttpGet("paths/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> ExportPaths([FromQuery] ReportFilter f, CancellationToken ct)
    {
        var r = await reports.PathsAsync(f, ct);
        XlsxColumn<PathRow>[] cols =
        [
            new("Mã chương trình", x => x.Code, Width: 18), new("Tên chương trình", x => x.Name, Width: 36),
            new("Số khóa bắt buộc", x => x.RequiredCourses == 0 && x.LearningPathId == 0 ? null : x.RequiredCourses),
            new("Lượt giao", x => x.Assigned), new("Hoàn thành", x => x.Completed), new("Đang thực hiện", x => x.InProgress),
            new("Quá hạn", x => x.Overdue), new("Tỷ lệ hoàn thành (%)", x => x.CompletionRate, XlsxExport.PercentFormat),
        ];
        return await ExportAsync("bao-cao-chuong-trinh", "Báo cáo chương trình đào tạo", f, cols, r.Rows.Append(r.Totals), ct);
    }

    // ───────── FR06-04 (QLĐT mọi lớp; GV lớp được phân công) ─────────

    [HttpGet("classes")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    public Task<List<ClassReportRow>> Classes([FromQuery] ClassReportFilter f, CancellationToken ct) =>
        reports.ClassesAsync(ScopedClasses(f), ct);

    [HttpGet("classes/export")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    public async Task<IActionResult> ExportClasses([FromQuery] ClassReportFilter f, CancellationToken ct)
    {
        var rows = await reports.ClassesAsync(ScopedClasses(f), ct);
        XlsxColumn<ClassReportRow>[] cols =
        [
            new("Mã lớp", x => x.ClassCode, Width: 20), new("Tên lớp", x => x.ClassName, Width: 30), new("Mã khóa", x => x.CourseCode),
            new("Trạng thái", x => x.Status), new("Bắt đầu", x => x.StartDate, XlsxExport.DateFormat), new("Kết thúc", x => x.EndDate, XlsxExport.DateFormat),
            new("Sức chứa", x => x.Capacity), new("Học viên", x => x.Learners), new("Hoàn thành", x => x.Completed),
            new("Chốt chưa đạt", x => x.Closed), new("Đang học", x => x.Active),
            new("Lượt yêu cầu tham dự", x => x.AttendanceRequired), new("Lượt tham dự", x => x.AttendanceAttended),
            new("Tỷ lệ tham dự (%)", x => x.AttendanceRate, XlsxExport.PercentFormat), new("Điểm TB", x => x.AverageScore, XlsxExport.ScoreFormat),
            new("Bài chờ chấm", x => x.PendingGrading), new("Tỷ lệ hoàn thành (%)", x => x.CompletionRate, XlsxExport.PercentFormat),
        ];
        var lines = new List<string>();
        if (f.From is not null || f.To is not null) lines.Add($"Lớp bắt đầu trong kỳ: {Fmt(f.From)} – {Fmt(f.To)}");
        if (!scope.IsTrainingManager) lines.Add("Phạm vi: lớp được phân công");
        return await ExportRawAsync("bao-cao-lop", "Báo cáo lớp", lines, cols, rows, f, ct);
    }

    [HttpGet("classes/{id:int}")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    public async Task<ClassReportDetail> ClassDetail(int id, CancellationToken ct)
    {
        await scope.EnsureCanManageClassAsync(id, ct);
        return await reports.ClassDetailAsync(id, ct);
    }

    [HttpGet("classes/{id:int}/export")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    public async Task<IActionResult> ExportClassDetail(int id, CancellationToken ct)
    {
        await scope.EnsureCanManageClassAsync(id, ct);
        var r = await reports.ClassDetailAsync(id, ct);
        XlsxColumn<ClassLearnerRow>[] cols =
        [
            new("Mã NV", x => x.EmployeeCode), new("Họ tên", x => x.FullName, Width: 26), new("Phòng ban", x => x.DepartmentName, Width: 24),
            new("Trạng thái", x => ReportRules.StatusLabel(x.Status), Width: 20), new("Kết quả", x => ReportRules.ResultLabel(x.Result)),
            new("Tiến độ (%)", x => x.ProgressPercent, XlsxExport.PercentFormat), new("Buổi yêu cầu (đã diễn ra)", x => x.SessionsRequired),
            new("Buổi tham dự", x => x.SessionsAttended), new("Buổi vắng", x => x.SessionsAbsent),
            new("Tỷ lệ tham dự (%)", x => x.AttendanceRate, XlsxExport.PercentFormat),
            new("Điểm TB quiz/bài tập", x => x.AssessmentAverage, XlsxExport.ScoreFormat), new("Bài chờ chấm", x => x.PendingGrading),
            new("Điểm tổng kết", x => x.FinalScore, XlsxExport.ScoreFormat), new("Ngày hoàn thành", x => x.CompletedAt, XlsxExport.DateTimeFormat, 17),
        ];
        var s = r.Summary;
        return await ExportRawAsync($"lop-{s.ClassCode}", $"Báo cáo lớp {s.ClassCode} — {s.CourseCode} {s.CourseName}",
            [$"Thời gian: {Fmt(s.StartDate)} – {Fmt(s.EndDate)}; trạng thái {s.Status}; {s.Learners} học viên"], cols, r.Learners,
            new { classId = id }, ct);
    }

    // ───────── FR06-05 ─────────

    /// <summary>Danh sách nhân viên để mở hồ sơ đào tạo, kèm số lượt học trong kỳ.</summary>
    [HttpGet("learners")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<PagedResult<LearnerRow>> Learners([FromQuery] LearnerFilter f, CancellationToken ct) => reports.LearnersAsync(f, ct);

    /// <summary>QLĐT xem hồ sơ đào tạo của một nhân viên.</summary>
    [HttpGet("learners/{userId:int}/profile")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<TrainingProfile> LearnerProfile(int userId, CancellationToken ct) => reports.ProfileAsync(userId, ct);

    [HttpGet("learners/{userId:int}/profile/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> ExportLearnerProfile(int userId, CancellationToken ct) =>
        await ExportProfileAsync(await reports.ProfileAsync(userId, ct), ct);

    /// <summary>Hồ sơ đào tạo của chính mình (mọi người dùng đã đăng nhập).</summary>
    [HttpGet("~/api/my/profile")]
    [Authorize]
    public Task<TrainingProfile> MyProfile(CancellationToken ct) => reports.ProfileAsync(scope.UserId, ct);

    [HttpGet("~/api/my/profile/export")]
    [Authorize]
    public async Task<IActionResult> ExportMyProfile(CancellationToken ct) =>
        await ExportProfileAsync(await reports.ProfileAsync(scope.UserId, ct), ct);

    private async Task<IActionResult> ExportProfileAsync(TrainingProfile p, CancellationToken ct)
    {
        XlsxColumn<ProfileEnrollment>[] cols =
        [
            new("Mã khóa", x => x.CourseCode), new("Tên khóa", x => x.CourseName, Width: 34), new("Hình thức", x => ReportRules.ModeLabel(x.DeliveryMode)),
            new("Phiên bản", x => x.VersionNo), new("Lớp", x => x.ClassCode), new("Nguồn", x => x.SourceLabel, Width: 22),
            new("Ngày ghi danh", x => x.EnrolledAt, XlsxExport.DateTimeFormat, 17), new("Hạn", x => x.DueDate, XlsxExport.DateFormat),
            new("Trạng thái", x => ReportRules.StatusLabel(x.Status), Width: 20), new("Tiến độ (%)", x => x.ProgressPercent, XlsxExport.PercentFormat),
            new("Kết quả", x => ReportRules.ResultLabel(x.Result)), new("Điểm", x => x.FinalScore, XlsxExport.ScoreFormat),
            new("Ngày hoàn thành", x => x.CompletedAt, XlsxExport.DateTimeFormat, 17), new("Số giờ", x => x.EstimatedHours, "0.#"),
        ];
        var s = p.Summary;
        return await ExportRawAsync($"ho-so-{p.EmployeeCode}", $"Hồ sơ đào tạo — {p.FullName} ({p.EmployeeCode})",
            [$"Phòng ban: {p.DepartmentName}; chức danh: {p.PositionName ?? "—"}",
             $"{s.Total} lượt hợp lệ, {s.Completed} hoàn thành, {s.Active} đang học, {s.Closed} chưa đạt; {s.CompletedHours:0.#} giờ đã hoàn thành"],
            cols, p.Enrollments, new { userId = p.UserId }, ct);
    }

    // ───────── tiện ích ─────────

    private IQueryable<Data.Entities.Class> ScopedClasses(ClassReportFilter f)
    {
        var q = db.Classes.AsQueryable();
        if (!scope.IsTrainingManager)
        {
            var uid = scope.UserId;
            q = q.Where(c => db.InstructorAssignments.Any(a => a.UserId == uid && a.ClassId == c.ClassId));
        }
        if (f.CourseId is { } courseId) q = q.Where(c => c.CourseId == courseId);
        if (!string.IsNullOrWhiteSpace(f.Status)) q = q.Where(c => c.Status == f.Status);
        if (f.From is { } from) q = q.Where(c => c.EndDate >= from);
        if (f.To is { } to) q = q.Where(c => c.StartDate <= to);
        return q;
    }

    private async Task<IActionResult> ExportAsync<T>(string name, string title, ReportFilter f, IReadOnlyList<XlsxColumn<T>> cols,
        IEnumerable<T> rows, CancellationToken ct) =>
        await ExportRawAsync(name, title, await DescribeAsync(f, ct), cols, rows, f, ct);

    private async Task<IActionResult> ExportRawAsync<T>(string name, string title, IEnumerable<string> lines, IReadOnlyList<XlsxColumn<T>> cols,
        IEnumerable<T> rows, object filter, CancellationToken ct)
    {
        var list = rows.ToList();
        var bytes = XlsxExport.Build("Báo cáo", title, lines, cols, list);
        audit.Log("REPORT_EXPORT", "Report", null, $"{name}: {list.Count} dòng", filter);
        await db.SaveChangesAsync(ct);
        return XlsxExport.File(bytes, name);
    }

    /// <summary>Mô tả bộ lọc ghi vào đầu tệp xuất — để số liệu đối chiếu được với màn hình (FR06-06).</summary>
    private async Task<List<string>> DescribeAsync(ReportFilter f, CancellationToken ct)
    {
        var lines = new List<string>
        {
            f.From is null && f.To is null ? "Kỳ: toàn bộ thời gian" : $"Kỳ (ngày ghi danh/ngày giao): {Fmt(f.From)} – {Fmt(f.To)}",
        };
        if (f.DepartmentId is { } d)
            lines.Add($"Phòng ban: {await db.Departments.Where(x => x.DepartmentId == d).Select(x => x.Name).FirstOrDefaultAsync(ct)} (gồm phòng ban con)");
        if (f.CourseId is { } c)
            lines.Add($"Khóa học: {await db.Courses.Where(x => x.CourseId == c).Select(x => x.Code + " — " + x.Name).FirstOrDefaultAsync(ct)}");
        if (f.ClassId is { } cl) lines.Add($"Lớp: {await db.Classes.Where(x => x.ClassId == cl).Select(x => x.Code).FirstOrDefaultAsync(ct)}");
        if (!string.IsNullOrWhiteSpace(f.DeliveryMode)) lines.Add($"Hình thức: {ReportRules.ModeLabel(f.DeliveryMode)}");
        if (f.LearningPathId is { } p)
            lines.Add($"Chương trình: {await db.LearningPaths.Where(x => x.LearningPathId == p).Select(x => x.Code).FirstOrDefaultAsync(ct)}");
        lines.Add("Không tính ghi danh Rút học/Hủy vào mẫu số; tỷ lệ để trống khi mẫu số bằng 0.");
        return lines;
    }

    private static string Fmt(DateOnly? d) => d?.ToString("dd/MM/yyyy") ?? "…";
}
