using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Reports;

/// <summary>
/// F06 Báo cáo (S11): dashboard KPI, báo cáo triển khai (FR06-01), kết quả (FR06-02), phòng ban và chương trình (FR06-03),
/// lớp phụ trách (FR06-04 — GV chỉ lớp được phân công), hồ sơ đào tạo (FR06-05) và xuất theo đúng bộ lọc (FR06-06).
/// Các endpoint <c>…/export</c> dựng báo cáo theo biểu mẫu (<see cref="ReportExports"/>) rồi trả tệp Excel, dữ liệu in PDF hoặc thông tin xem trước
/// (<see cref="ExportOptions"/>). Mỗi lần xuất Excel/PDF ghi AuditLogs <c>REPORT_EXPORT</c> kèm bộ lọc.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController(AppDbContext db, ReportService reports, ReportExports exports, ScopeService scope, AuditService audit) : ControllerBase
{
    // ───────── Dashboard ─────────

    [HttpGet("dashboard")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<DashboardView> Dashboard([FromQuery] ReportFilter f, CancellationToken ct) => reports.DashboardAsync(f, ct);

    /// <summary>Số việc đang chờ xử lý ở trang Tổng quan (không theo kỳ).</summary>
    [HttpGet("work-queue")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<WorkQueue> WorkQueue(CancellationToken ct) => reports.WorkQueueAsync(ct);

    [HttpGet("dashboard/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportDashboard([FromQuery] ReportFilter f, [FromQuery] ExportOptions x, CancellationToken ct) =>
        await DeliverAsync("tong-quan", await exports.DashboardAsync(f, x.Detail, ct), x, f, ct);

    // ───────── FR06-01 ─────────

    [HttpGet("deployment")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<DeploymentReport> Deployment([FromQuery] ReportFilter f, CancellationToken ct) => reports.DeploymentAsync(f, ct);

    /// <summary>Các đợt giao học, mở đăng ký tạo trong kỳ.</summary>
    [HttpGet("deployment/batches")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<BatchReportRow[]> Batches([FromQuery] ReportFilter f, CancellationToken ct) => reports.BatchesAsync(f, ct);

    [HttpGet("deployment/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportDeployment([FromQuery] ReportFilter f, [FromQuery] ExportOptions x, CancellationToken ct) =>
        await DeliverAsync("bao-cao-trien-khai", await exports.DeploymentAsync(f, x.Detail, ct), x, f, ct);

    /// <summary>Chỉ phần chi tiết từng ghi danh theo bộ lọc (tối đa <see cref="ReportRules.MaxExportRows"/> dòng).</summary>
    [HttpGet("enrollments/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportEnrollments([FromQuery] ReportFilter f, [FromQuery] ExportOptions x, CancellationToken ct) =>
        await DeliverAsync("chi-tiet-ghi-danh", await exports.EnrollmentsAsync(f, ct), x, f, ct);

    // ───────── FR06-02 ─────────

    [HttpGet("results")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<ResultReport> Results([FromQuery] ReportFilter f, CancellationToken ct) => reports.ResultsAsync(f, ct);

    [HttpGet("results/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportResults([FromQuery] ReportFilter f, [FromQuery] ExportOptions x, CancellationToken ct) =>
        await DeliverAsync("bao-cao-ket-qua", await exports.ResultsAsync(f, x.Detail, ct), x, f, ct);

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
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportCourseResult(int courseId, [FromQuery] ReportFilter f, [FromQuery] ExportOptions x, CancellationToken ct) =>
        await DeliverAsync($"ket-qua-khoa-{courseId}", await exports.CourseResultAsync(courseId, f, ct), x, f, ct);

    // ───────── FR06-03 ─────────

    [HttpGet("departments")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<DepartmentReport> Departments([FromQuery] ReportFilter f, CancellationToken ct) => reports.DepartmentsAsync(f, ct);

    [HttpGet("departments/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportDepartments([FromQuery] ReportFilter f, [FromQuery] ExportOptions x, CancellationToken ct) =>
        await DeliverAsync("bao-cao-phong-ban", await exports.DepartmentsAsync(f, x.Detail, ct), x, f, ct);

    [HttpGet("paths")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public Task<PathReport> Paths([FromQuery] ReportFilter f, CancellationToken ct) => reports.PathsAsync(f, ct);

    [HttpGet("paths/export")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportPaths([FromQuery] ReportFilter f, [FromQuery] ExportOptions x, CancellationToken ct) =>
        await DeliverAsync("bao-cao-chuong-trinh", await exports.PathsAsync(f, x.Detail, ct), x, f, ct);

    // ───────── FR06-04 (QLĐT mọi lớp; GV lớp được phân công) ─────────

    [HttpGet("classes")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    public Task<List<ClassReportRow>> Classes([FromQuery] ClassReportFilter f, CancellationToken ct) =>
        reports.ClassesAsync(ScopedClasses(f), ct);

    [HttpGet("classes/export")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportClasses([FromQuery] ClassReportFilter f, [FromQuery] ExportOptions x, CancellationToken ct) =>
        await DeliverAsync("bao-cao-lop", await exports.ClassesAsync(ScopedClasses(f), f, x.Detail, ct), x, f, ct);

    [HttpGet("classes/{id:int}")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    public async Task<ClassReportDetail> ClassDetail(int id, CancellationToken ct)
    {
        await scope.EnsureCanManageClassAsync(id, ct);
        return await reports.ClassDetailAsync(id, ct);
    }

    [HttpGet("classes/{id:int}/export")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportClassDetail(int id, [FromQuery] ExportOptions x, CancellationToken ct)
    {
        await scope.EnsureCanManageClassAsync(id, ct);
        return await DeliverAsync($"lop-{id}", await exports.ClassDetailAsync(id, ct), x, new { classId = id }, ct);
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
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportLearnerProfile(int userId, [FromQuery] ExportOptions x, CancellationToken ct) =>
        await DeliverAsync($"ho-so-{userId}", await exports.ProfileAsync(userId, ct), x, new { userId }, ct);

    /// <summary>Hồ sơ đào tạo của chính mình (mọi người dùng đã đăng nhập).</summary>
    [HttpGet("~/api/my/profile")]
    [Authorize]
    public Task<TrainingProfile> MyProfile(CancellationToken ct) => reports.ProfileAsync(scope.UserId, ct);

    [HttpGet("~/api/my/profile/export")]
    [Authorize]
    [ProducesResponseType<PrintReport>(200)]
    public async Task<IActionResult> ExportMyProfile([FromQuery] ExportOptions x, CancellationToken ct) =>
        await DeliverAsync($"ho-so-{scope.UserId}", await exports.ProfileAsync(scope.UserId, ct), x, new { userId = scope.UserId }, ct);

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
        if (f.InstructorId is { } ins) q = q.Where(c => db.InstructorAssignments.Any(a => a.UserId == ins && a.ClassId == c.ClassId));
        if (f.From is { } from) q = q.Where(c => c.EndDate >= from);
        if (f.To is { } to) q = q.Where(c => c.StartDate <= to);
        return q;
    }

    /// <summary>Trả báo cáo theo định dạng yêu cầu. Xem trước không ghi nhật ký; Excel và PDF có ghi.</summary>
    private async Task<IActionResult> DeliverAsync(string slug, ReportDocument doc, ExportOptions x, object filter, CancellationToken ct)
    {
        var format = string.IsNullOrWhiteSpace(x.Format) ? "xlsx" : x.Format.ToLowerInvariant();
        if (format is not ("xlsx" or "pdf" or "preview")) throw new BusinessException("Định dạng xuất không hợp lệ.");
        if (format == "preview") return Ok(PrintReport.From(doc, withRows: false));
        if (format == "pdf" && doc.DataRows > ReportRules.MaxPrintRows)
            throw new BusinessException(
                $"Báo cáo có {doc.DataRows} dòng, vượt {ReportRules.MaxPrintRows} dòng của bản PDF. Hãy thu hẹp bộ lọc hoặc xuất Excel.",
                StatusCodes.Status422UnprocessableEntity, "PDF_TOO_LARGE");
        audit.Log("REPORT_EXPORT", "Report", null, $"{slug}: {doc.DataRows} dòng ({format.ToUpperInvariant()})", filter);
        await db.SaveChangesAsync(ct);
        return format == "pdf" ? Ok(PrintReport.From(doc, withRows: true)) : XlsxExport.File(XlsxExport.Build(doc), doc.FileName);
    }
}
