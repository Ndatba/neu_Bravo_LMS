using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Training;

public record EnrollmentListItem(int EnrollmentId, int UserId, string FullName, string Username, string? DepartmentName,
    int CourseId, string CourseCode, string CourseName, int VersionNo, int? ClassId, string? ClassCode,
    string Source, int? TrainingAssignmentId, Guid? BatchId, string? SourceLabel,
    DateTime EnrolledAt, DateTime? StartedAt, DateOnly? DueDate, string Status, decimal ProgressPercent,
    DateTime? CompletedAt, string? Result, bool IsOverdue, string EmployeeCode, string? PositionName, decimal? FinalScore)
{
    /// <summary>Hoạt động bắt buộc đã hoàn thành / tổng hoạt động bắt buộc của phiên bản đang học (cùng cách tính với tiến độ).</summary>
    public int DoneActivities { get; init; }
    public int TotalActivities { get; init; }
}

/// <summary>Một lần làm quiz, nộp bài hoặc điểm danh. <c>Status</c> là mã trạng thái của bảng nguồn.</summary>
public record EnrollmentRecord(DateTime? At, int? No, decimal? Score, string Status);
public record EnrollmentActivity(int ActivityId, string ModuleTitle, string Title, string ActivityType, bool IsRequired,
    string Status, DateTime? CompletedAt, decimal? BestScore, EnrollmentRecord[] Records);
public record EnrollmentPath(int LearningPathId, string Code, string Name);
public record EnrollmentHistory(DateTime CreatedAt, string Action, string? UserName, string? Note);
/// <summary>Chi tiết một ghi danh: thông tin, từng hoạt động, chương trình đang dùng chung ghi danh (tính động) và nhật ký.</summary>
public record EnrollmentDetail(EnrollmentListItem Info, EnrollmentActivity[] Activities, EnrollmentPath[] Paths, EnrollmentHistory[] History);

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
    /// <summary><c>PASSED</c>, <c>FAILED</c> hoặc <c>NONE</c> (chưa có kết quả).</summary>
    public string? Result { get; set; }
    public string? DeliveryMode { get; set; }
    /// <summary>Ngày ghi danh (giờ VN, tính trọn hai đầu).</summary>
    public DateOnly? EnrolledFrom { get; set; }
    public DateOnly? EnrolledTo { get; set; }
    public DateOnly? DueFrom { get; set; }
    public DateOnly? DueTo { get; set; }
    /// <summary>Ghi danh do một đợt giao học tạo ra.</summary>
    public Guid? BatchId { get; set; }
    /// <summary>Chỉ ghi danh thuộc các khóa của chương trình, của người được giao chương trình.</summary>
    public int? LearningPathId { get; set; }
    /// <summary>Gồm cả phòng ban con (như giao học và báo cáo).</summary>
    public int? DepartmentId { get; set; }
}

public record CancelEnrollmentRequest([Required] string Status, [Required, MaxLength(500)] string Reason);
public record DueDateRequest(DateOnly? DueDate);

/// <summary>
/// FR03-10 Danh sách ghi danh: QLĐT xem mọi khóa/lớp; GV xem học viên lớp mình dạy (<c>classId</c>)
/// hoặc khóa Self-paced mình phụ trách nội dung (<c>courseId</c>, không gồm ghi danh lớp — lớp cần phân công riêng).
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
            if (f.ClassId is { } cid) await scope.EnsureCanManageClassAsync(cid, ct);
            else if (f.CourseId is { } own) await scope.EnsureCanManageCourseAsync(own, ct);
            else throw ScopeService.Forbidden();
        }
        var today = ClassRules.Today(DateTime.UtcNow);
        var query = db.Enrollments.AsQueryable();
        if (!scope.IsTrainingManager && f.ClassId is null) query = query.Where(e => e.ClassId == null);
        if (f.CourseId is { } courseId) query = query.Where(e => e.CourseId == courseId);
        if (f.ClassId is { } classId) query = query.Where(e => e.ClassId == classId);
        if (!string.IsNullOrWhiteSpace(f.Status))
            query = f.Status switch
            {
                "ACTIVE" => query.Where(e => e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress),
                // Hợp lệ = không tính Rút học/Hủy, cùng định nghĩa với báo cáo
                "VALID" => query.Where(e => e.Status != EnrollmentStatus.Withdrawn && e.Status != EnrollmentStatus.Cancelled),
                "EXCLUDED" => query.Where(e => e.Status == EnrollmentStatus.Withdrawn || e.Status == EnrollmentStatus.Cancelled),
                _ => query.Where(e => e.Status == f.Status),
            };
        if (!string.IsNullOrWhiteSpace(f.Source)) query = query.Where(e => e.Source == f.Source);
        if (f.Overdue == true)
            query = query.Where(e => (e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress)
                                     && e.DueDate != null && e.DueDate < today);
        if (f.Result == "NONE") query = query.Where(e => e.Result == null);
        else if (!string.IsNullOrWhiteSpace(f.Result)) query = query.Where(e => e.Result == f.Result);
        if (f.EnrolledFrom is not null || f.EnrolledTo is not null)
        {
            var (from, to) = Reports.ReportService.Period(f.EnrolledFrom, f.EnrolledTo);
            if (from is { } a) query = query.Where(e => e.EnrolledAt >= a);
            if (to is { } b) query = query.Where(e => e.EnrolledAt < b);
        }
        if (f.DueFrom is { } dueFrom) query = query.Where(e => e.DueDate >= dueFrom);
        if (f.DueTo is { } dueTo) query = query.Where(e => e.DueDate <= dueTo);
        if (f.BatchId is { } batch)
            query = query.Where(e => db.TrainingAssignments.Any(t => t.TrainingAssignmentId == e.TrainingAssignmentId && t.BatchId == batch));
        if (f.LearningPathId is { } pathId)
            query = query.Where(e => db.LearningPathCourses.Any(x => x.LearningPathId == pathId && x.CourseId == e.CourseId)
                                     && db.TrainingAssignments.Any(t => t.LearningPathId == pathId && t.Mode == AssignmentModes.Assign
                                                                        && t.Status == AssignmentStatus.Active && t.TargetId == e.UserId));
        if (!string.IsNullOrWhiteSpace(f.DeliveryMode))
            query = query.Where(e => db.Courses.Any(c => c.CourseId == e.CourseId && c.DeliveryMode == f.DeliveryMode));
        if (f.DepartmentId is { } departmentId)
        {
            var parentOf = await db.Departments.ToDictionaryAsync(d => d.DepartmentId, d => d.ParentId, ct);
            var depts = OrgRules.WithDescendants(parentOf, [departmentId]).ToArray();
            query = query.Where(e => db.Users.Any(u => u.UserId == e.UserId && depts.Contains(u.DepartmentId)));
        }
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var kw = f.Q.Trim();
            query = query.Where(e => db.Users.Any(u => u.UserId == e.UserId
                                                       && (u.FullName.Contains(kw) || u.Username.Contains(kw) || u.EmployeeCode.Contains(kw))));
        }

        return await PageAsync(query, new PageQuery(f.Page, f.PageSize), today, ct);
    }

    private async Task<PagedResult<EnrollmentListItem>> PageAsync(IQueryable<Enrollment> query, PageQuery paging, DateOnly today, CancellationToken ct)
    {
        var page = await query
            .OrderBy(e => e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress ? 0 : 1)
            .ThenByDescending(e => e.EnrolledAt).ThenBy(e => e.EnrollmentId)
            .Select(e => new
            {
                e.EnrollmentId, e.UserId,
                User = db.Users.Where(u => u.UserId == e.UserId).Select(u => new { u.FullName, u.Username, u.EmployeeCode, Dept = u.Department!.Name, Pos = u.Position!.Name }).First(),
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
                e.EnrolledAt, e.StartedAt, e.DueDate, e.Status, e.ProgressPercent, e.CompletedAt, e.Result, e.FinalScore,
                Total = db.LearningActivities.Count(a => a.CourseVersionId == e.CourseVersionId && a.IsRequired),
                Done = db.ActivityProgress.Count(p => p.EnrollmentId == e.EnrollmentId && p.Status == ProgressStatus.Completed
                                                      && db.LearningActivities.Any(a => a.ActivityId == p.ActivityId && a.IsRequired)),
            })
            .ToPagedAsync(paging, ct);

        return new PagedResult<EnrollmentListItem>(page.Items.Select(e => new EnrollmentListItem(
                e.EnrollmentId, e.UserId, e.User.FullName, e.User.Username, e.User.Dept, e.CourseId, e.Course.Code, e.Course.Name,
                e.VersionNo, e.ClassId, e.ClassCode, e.Source, e.TrainingAssignmentId, e.Ta?.BatchId,
                e.Ta is null ? "Tự đăng ký" : e.Ta.PathCode is { } code ? $"Chương trình {code}" : e.Ta.IsClass ? "Giao lớp" : "Giao khóa",
                e.EnrolledAt, e.StartedAt, e.DueDate, e.Status, e.ProgressPercent, e.CompletedAt, e.Result,
                EnrollmentRules.IsActive(e.Status) && e.DueDate is { } d && d < today,
                e.User.EmployeeCode, e.User.Pos, e.FinalScore) { DoneActivities = e.Done, TotalActivities = e.Total }).ToList(),
            page.Total, page.Page, page.PageSize);
    }

    /// <summary>
    /// Chi tiết ghi danh: QLĐT mọi ghi danh; GV trong phạm vi phụ trách (lớp Blended, hoặc khóa Self-paced được giao nội dung).
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<EnrollmentDetail> Get(int id, CancellationToken ct)
    {
        var e = await db.Enrollments.AsNoTracking().SingleOrDefaultAsync(x => x.EnrollmentId == id, ct)
                ?? throw new BusinessException("Không tìm thấy ghi danh.", StatusCodes.Status404NotFound);
        if (e.ClassId is { } classId) await scope.EnsureCanManageClassAsync(classId, ct);
        else await scope.EnsureCanManageCourseAsync(e.CourseId, ct);

        var info = (await PageAsync(db.Enrollments.Where(x => x.EnrollmentId == id), new PageQuery(1, 1), ClassRules.Today(DateTime.UtcNow), ct)).Items[0];
        var activities = await (from a in db.LearningActivities
                                join m in db.Modules on a.ModuleId equals m.ModuleId
                                where a.CourseVersionId == e.CourseVersionId
                                orderby m.SortOrder, a.SortOrder
                                select new { a.ActivityId, Module = m.Title, a.Title, a.ActivityType, a.IsRequired }).ToListAsync(ct);
        var progress = await db.ActivityProgress.Where(p => p.EnrollmentId == id).ToDictionaryAsync(p => p.ActivityId, ct);
        var records = (await db.QuizAttempts.Where(q => q.EnrollmentId == id).OrderBy(q => q.AttemptNo)
                .Select(q => new { q.ActivityId, At = (DateTime?)(q.SubmittedAt ?? q.StartedAt), No = (int?)q.AttemptNo, q.Score, q.Status }).ToListAsync(ct))
            .Concat(await db.AssignmentSubmissions.Where(s => s.EnrollmentId == id).OrderBy(s => s.SubmissionNo)
                .Select(s => new { s.ActivityId, At = (DateTime?)s.SubmittedAt, No = (int?)s.SubmissionNo, s.Score, s.Status }).ToListAsync(ct))
            .Concat(await (from t in db.Attendances
                           join s in db.ClassSessions on t.SessionId equals s.SessionId
                           where t.EnrollmentId == id
                           orderby s.StartTime
                           select new { s.ActivityId, At = (DateTime?)s.StartTime, No = (int?)null, Score = (decimal?)null, t.Status }).ToListAsync(ct))
            .ToLookup(r => r.ActivityId, r => new EnrollmentRecord(r.At, r.No, r.Score, r.Status));
        var paths = await (from p in db.LearningPaths
                           where db.LearningPathCourses.Any(c => c.LearningPathId == p.LearningPathId && c.CourseId == e.CourseId)
                                 && db.TrainingAssignments.Any(t => t.LearningPathId == p.LearningPathId && t.Mode == AssignmentModes.Assign
                                                                    && t.Status == AssignmentStatus.Active && t.TargetId == e.UserId)
                           orderby p.Code
                           select new EnrollmentPath(p.LearningPathId, p.Code, p.Name)).ToArrayAsync(ct);
        var history = await db.AuditLogs.Where(l => l.EntityType == Entity && l.EntityId == id).OrderByDescending(l => l.AuditLogId).Take(50)
            .Select(l => new EnrollmentHistory(l.CreatedAt, l.Action,
                db.Users.Where(u => u.UserId == l.UserId).Select(u => u.FullName).FirstOrDefault(), l.Note)).ToArrayAsync(ct);

        return new EnrollmentDetail(info, activities.Select(a =>
        {
            var p = progress.GetValueOrDefault(a.ActivityId);
            return new EnrollmentActivity(a.ActivityId, a.Module, a.Title, a.ActivityType, a.IsRequired,
                p?.Status ?? ProgressStatus.NotStarted, p?.CompletedAt, p?.BestScore, records[a.ActivityId].ToArray());
        }).ToArray(), paths, history);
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
