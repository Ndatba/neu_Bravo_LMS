using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Training;

public record EnrollmentListItem(int EnrollmentId, int UserId, string FullName, string Username, string? DepartmentName,
    int CourseId, string CourseCode, string CourseName, int VersionNo, int? ClassId, string? ClassCode,
    string Source, int? TrainingAssignmentId, Guid? BatchId, string? SourceLabel,
    DateTime EnrolledAt, DateTime? StartedAt, DateOnly? DueDate, string Status, decimal ProgressPercent,
    DateTime? CompletedAt, string? Result, bool IsOverdue);

public class EnrollmentFilter
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Q { get; set; }
    public int? CourseId { get; set; }
    public int? ClassId { get; set; }
    public string? Status { get; set; }
    public string? Source { get; set; }
    public bool? Overdue { get; set; }
}

public record CancelEnrollmentRequest([Required] string Status, [Required, MaxLength(500)] string Reason);
public record DueDateRequest(DateOnly? DueDate);

/// <summary>
/// FR03-10 Danh sách ghi danh: QLĐT xem mọi khóa/lớp; GV xem học viên lớp mình dạy (cần <c>classId</c>).
/// Hủy/rút ghi danh (lý do ghi AuditLogs, trả chỗ lớp) và điều chỉnh hạn cá nhân. Không xóa ghi danh để giữ lịch sử.
/// </summary>
[ApiController]
[Route("api/enrollments")]
[Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
public class EnrollmentsController(AppDbContext db, ScopeService scope, AuditService audit, Notifier notifier) : ControllerBase
{
    private const string Entity = "Enrollment";

    [HttpGet]
    public async Task<PagedResult<EnrollmentListItem>> List([FromQuery] EnrollmentFilter f, CancellationToken ct)
    {
        if (!scope.IsTrainingManager)
        {
            if (f.ClassId is not { } cid) throw ScopeService.Forbidden();
            await scope.EnsureCanManageClassAsync(cid, ct);
        }
        var today = ClassRules.Today(DateTime.UtcNow);
        var query = db.Enrollments.AsQueryable();
        if (f.CourseId is { } courseId) query = query.Where(e => e.CourseId == courseId);
        if (f.ClassId is { } classId) query = query.Where(e => e.ClassId == classId);
        if (!string.IsNullOrWhiteSpace(f.Status))
            query = f.Status == "ACTIVE"
                ? query.Where(e => e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress)
                : query.Where(e => e.Status == f.Status);
        if (!string.IsNullOrWhiteSpace(f.Source)) query = query.Where(e => e.Source == f.Source);
        if (f.Overdue == true)
            query = query.Where(e => (e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress)
                                     && e.DueDate != null && e.DueDate < today);
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var kw = f.Q.Trim();
            query = query.Where(e => db.Users.Any(u => u.UserId == e.UserId
                                                       && (u.FullName.Contains(kw) || u.Username.Contains(kw) || u.EmployeeCode.Contains(kw))));
        }

        var page = await query
            .OrderBy(e => e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress ? 0 : 1)
            .ThenByDescending(e => e.EnrolledAt).ThenBy(e => e.EnrollmentId)
            .Select(e => new
            {
                e.EnrollmentId, e.UserId,
                User = db.Users.Where(u => u.UserId == e.UserId).Select(u => new { u.FullName, u.Username, Dept = u.Department!.Name }).First(),
                e.CourseId,
                Course = db.Courses.Where(c => c.CourseId == e.CourseId).Select(c => new { c.Code, c.Name }).First(),
                VersionNo = db.CourseVersions.Where(v => v.CourseVersionId == e.CourseVersionId).Select(v => v.VersionNo).First(),
                e.ClassId, ClassCode = db.Classes.Where(c => c.ClassId == e.ClassId).Select(c => c.Code).FirstOrDefault(),
                e.Source, e.TrainingAssignmentId,
                Ta = db.TrainingAssignments.Where(t => t.TrainingAssignmentId == e.TrainingAssignmentId)
                    .Select(t => new
                    {
                        t.BatchId,
                        PathCode = db.LearningPaths.Where(p => p.LearningPathId == t.LearningPathId).Select(p => p.Code).FirstOrDefault(),
                        IsClass = t.ClassId != null,
                    }).FirstOrDefault(),
                e.EnrolledAt, e.StartedAt, e.DueDate, e.Status, e.ProgressPercent, e.CompletedAt, e.Result,
            })
            .ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);

        return new PagedResult<EnrollmentListItem>(page.Items.Select(e => new EnrollmentListItem(
                e.EnrollmentId, e.UserId, e.User.FullName, e.User.Username, e.User.Dept, e.CourseId, e.Course.Code, e.Course.Name,
                e.VersionNo, e.ClassId, e.ClassCode, e.Source, e.TrainingAssignmentId, e.Ta?.BatchId,
                e.Ta is null ? "Tự đăng ký" : e.Ta.PathCode is { } code ? $"Chương trình {code}" : e.Ta.IsClass ? "Giao lớp" : "Giao khóa",
                e.EnrolledAt, e.StartedAt, e.DueDate, e.Status, e.ProgressPercent, e.CompletedAt, e.Result,
                EnrollmentRules.IsActive(e.Status) && e.DueDate is { } d && d < today)).ToList(),
            page.Total, page.Page, page.PageSize);
    }

    /// <summary>
    /// QLĐT rút (<c>WITHDRAWN</c>, theo đề nghị của nhân viên) hoặc hủy (<c>CANCELLED</c>) một ghi danh đang hiệu lực.
    /// Lý do ghi AuditLogs; ghi danh lớp trả lại chỗ trong cùng giao dịch. Sau đó có thể giao lại (T4).
    /// </summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> Cancel(int id, CancelEnrollmentRequest req, CancellationToken ct)
    {
        if (req.Status is not (EnrollmentStatus.Withdrawn or EnrollmentStatus.Cancelled))
            throw new BusinessException("Chọn Rút học hoặc Hủy ghi danh.");
        var e = await db.Enrollments.SingleOrDefaultAsync(x => x.EnrollmentId == id, ct)
                ?? throw new BusinessException("Không tìm thấy ghi danh.", StatusCodes.Status404NotFound);
        if (!EnrollmentRules.IsActive(e.Status))
            throw new BusinessException("Chỉ rút/hủy được ghi danh chưa bắt đầu hoặc đang học.", StatusCodes.Status409Conflict);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        e.Status = req.Status;
        if (e.ClassId is { } classId)
            await db.Classes.Where(c => c.ClassId == classId && c.EnrolledCount > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.EnrolledCount, c => c.EnrolledCount - 1), ct);
        var course = await db.Courses.Where(c => c.CourseId == e.CourseId).Select(c => c.Code).SingleAsync(ct);
        var reason = req.Reason.Trim();
        notifier.Send([e.UserId], NotificationTypes.Enrollment,
            req.Status == EnrollmentStatus.Withdrawn ? $"Bạn đã được rút khỏi khóa {course}" : $"Ghi danh khóa {course} của bạn đã bị hủy", reason);
        audit.Log(req.Status == EnrollmentStatus.Withdrawn ? "ENROLLMENT_WITHDRAW" : "ENROLLMENT_CANCEL", Entity, id, reason);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    /// <summary>Điều chỉnh hạn cá nhân của ghi danh đang hiệu lực (ví dụ rút ngắn theo hạn chương trình mới — mục 4.5).</summary>
    [HttpPut("{id:int}/due-date")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<IActionResult> SetDueDate(int id, DueDateRequest req, CancellationToken ct)
    {
        var e = await db.Enrollments.SingleOrDefaultAsync(x => x.EnrollmentId == id, ct)
                ?? throw new BusinessException("Không tìm thấy ghi danh.", StatusCodes.Status404NotFound);
        if (!EnrollmentRules.IsActive(e.Status)) throw new BusinessException("Chỉ đổi hạn ghi danh đang hiệu lực.", StatusCodes.Status409Conflict);
        if (req.DueDate is { } d && d < ClassRules.Today(DateTime.UtcNow)) throw new BusinessException("Hạn mới đã qua.");
        if (e.DueDate == req.DueDate) return NoContent();
        var old = e.DueDate;
        e.DueDate = req.DueDate;
        var course = await db.Courses.Where(c => c.CourseId == e.CourseId).Select(c => c.Code).SingleAsync(ct);
        notifier.Send([e.UserId], NotificationTypes.Enrollment, $"Hạn học khóa {course} đổi thành {Fmt(req.DueDate)}");
        audit.Log("ENROLLMENT_DUE", Entity, id, $"{Fmt(old)} → {Fmt(req.DueDate)}");
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static string Fmt(DateOnly? d) => d is { } x ? x.ToString("dd/MM/yyyy") : "không hạn";
}
