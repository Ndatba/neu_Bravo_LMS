using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Training;

public record PathListItem(int LearningPathId, string Code, string Name, string Status, int? DefaultDurationDays,
    int CourseCount, int RequiredCount, int AssignedCount);

public record PathCourseDto(int CourseId, string Code, string Name, string DeliveryMode, string CourseStatus,
    int? PublishedVersionNo, int SortOrder, bool IsRequired, int? PrerequisiteCourseId, bool AcceptPriorResult);

public record PathDetail(int LearningPathId, string Code, string Name, string? Description, int? DefaultDurationDays,
    string Status, int AssignedCount, bool CoursesLocked, PathCourseDto[] Courses, string[] ActivationIssues);

public class PathFilter
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Q { get; set; }
    public string? Status { get; set; }
}

public record CreatePathRequest(
    [Required, MaxLength(30)] string Code,
    [Required, MaxLength(250)] string Name,
    string? Description,
    [Range(1, 3650)] int? DefaultDurationDays);

public record UpdatePathRequest(
    [Required, MaxLength(250)] string Name,
    string? Description,
    [Range(1, 3650)] int? DefaultDurationDays);

public record SetPathCoursesRequest([Required] PathCourseItem[] Courses);

/// <summary>
/// FR03-01 Chương trình đào tạo (QLĐT). Chương trình tham chiếu <b>khóa</b>, không phải phiên bản (BR-16).
/// Nháp → Đang áp dụng (kiểm tra mọi khóa đã xuất bản) → Ngừng áp dụng. Đã giao cho nhân viên thì khóa danh sách khóa học.
/// </summary>
[ApiController]
[Route("api/learning-paths")]
[Authorize(Roles = RoleCodes.TrainingManager)]
public class LearningPathsController(AppDbContext db, AuditService audit) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<PathListItem>> List([FromQuery] PathFilter f, CancellationToken ct)
    {
        var query = db.LearningPaths.AsQueryable();
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var kw = f.Q.Trim();
            query = query.Where(p => p.Code.Contains(kw) || p.Name.Contains(kw));
        }
        if (!string.IsNullOrWhiteSpace(f.Status)) query = query.Where(p => p.Status == f.Status);
        return await query.OrderBy(p => p.Status == PathStatus.Archived).ThenBy(p => p.Code)
            .Select(p => new PathListItem(p.LearningPathId, p.Code, p.Name, p.Status, p.DefaultDurationDays,
                db.LearningPathCourses.Count(c => c.LearningPathId == p.LearningPathId),
                db.LearningPathCourses.Count(c => c.LearningPathId == p.LearningPathId && c.IsRequired),
                db.TrainingAssignments.Count(t => t.LearningPathId == p.LearningPathId && t.Status == AssignmentStatus.Active)))
            .ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);
    }

    [HttpGet("{id:int}")]
    public async Task<PathDetail> Get(int id, CancellationToken ct)
    {
        var p = await Load(id, ct);
        var courses = await db.LearningPathCourses.Where(x => x.LearningPathId == id)
            .Join(db.Courses, x => x.CourseId, c => c.CourseId, (x, c) => new { x, c })
            .OrderBy(r => r.x.SortOrder)
            .Select(r => new PathCourseDto(r.c.CourseId, r.c.Code, r.c.Name, r.c.DeliveryMode, r.c.Status,
                r.c.Versions.Where(v => v.Status == VersionStatus.Published).Select(v => (int?)v.VersionNo).FirstOrDefault(),
                r.x.SortOrder, r.x.IsRequired, r.x.PrerequisiteCourseId, r.x.AcceptPriorResult))
            .ToArrayAsync(ct);
        var assigned = await AssignedCountAsync(id, ct);
        var issues = PathRules.ActivationIssues(courses
            .Select(c => new PathCourseFacts(c.Code, c.CourseStatus, c.PublishedVersionNo is not null, c.IsRequired)).ToList());
        return new PathDetail(p.LearningPathId, p.Code, p.Name, p.Description, p.DefaultDurationDays, p.Status, assigned,
            CoursesLocked: assigned > 0 || p.Status == PathStatus.Archived, courses, issues.ToArray());
    }

    [HttpPost]
    public async Task<ActionResult<PathDetail>> Create(CreatePathRequest req, CancellationToken ct)
    {
        var code = req.Code.Trim().ToUpperInvariant();
        if (!PathRules.IsValidCode(code))
            throw new BusinessException("Mã chương trình chỉ gồm chữ in hoa không dấu, số và các dấu . _ -");
        if (await db.LearningPaths.AnyAsync(p => p.Code == code, ct))
            throw new BusinessException("Mã chương trình đã tồn tại.", StatusCodes.Status409Conflict);
        var p = new LearningPath
        {
            Code = code, Name = req.Name.Trim(), Description = Clean(req.Description),
            DefaultDurationDays = req.DefaultDurationDays, Status = PathStatus.Draft,
        };
        db.LearningPaths.Add(p);
        await db.SaveChangesAsync(ct);
        audit.Log("PATH_CREATE", "LearningPath", p.LearningPathId, data: new { p.Code, p.Name });
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = p.LearningPathId }, await Get(p.LearningPathId, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<PathDetail> Update(int id, UpdatePathRequest req, CancellationToken ct)
    {
        var p = await Load(id, ct);
        if (p.Status == PathStatus.Archived) throw new BusinessException("Chương trình đã ngừng áp dụng; khôi phục trước khi sửa.");
        p.Name = req.Name.Trim();
        p.Description = Clean(req.Description);
        p.DefaultDurationDays = req.DefaultDurationDays;
        audit.Log("PATH_UPDATE", "LearningPath", id, data: new { p.Name, p.DefaultDurationDays });
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>
    /// Đặt lại danh sách khóa (thứ tự theo danh sách gửi lên). Chỉ khi chương trình chưa giao cho ai và chưa ngừng áp dụng:
    /// đổi khóa sau khi giao sẽ làm lệch tiến độ của người đã được giao.
    /// </summary>
    [HttpPut("{id:int}/courses")]
    public async Task<PathDetail> SetCourses(int id, SetPathCoursesRequest req, CancellationToken ct)
    {
        var p = await Load(id, ct);
        if (p.Status == PathStatus.Archived) throw new BusinessException("Chương trình đã ngừng áp dụng.", StatusCodes.Status409Conflict);
        var assigned = await AssignedCountAsync(id, ct);
        if (assigned > 0)
            throw new BusinessException($"Chương trình đã giao cho {assigned} nhân viên nên không đổi được danh sách khóa. "
                                        + "Hãy tạo chương trình mới (có thể dùng lại các khóa).", StatusCodes.Status409Conflict, "PATH_LOCKED");

        var items = req.Courses;
        var ids = items.Select(i => i.CourseId).Distinct().ToArray();
        var courses = await db.Courses.Where(c => ids.Contains(c.CourseId)).ToDictionaryAsync(c => c.CourseId, ct);
        if (courses.Count != ids.Length) throw new BusinessException("Có khóa học không tồn tại.");
        var error = PathRules.ValidateCourses(items, courses.ToDictionary(c => c.Key, c => c.Value.Code));
        if (error is not null) throw new BusinessException(error);
        var archived = courses.Values.FirstOrDefault(c => c.Status != CourseStatus.Active);
        if (archived is not null) throw new BusinessException($"Khóa {archived.Code} đã ngừng công bố, không thêm vào chương trình được.");

        // Hai bước để không vướng khóa ngoại kép (LearningPathId, PrerequisiteCourseId): bỏ tiên quyết + xóa khóa bị loại, rồi ghi lại
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await db.LearningPathCourses.Where(x => x.LearningPathId == id).ToListAsync(ct);
        foreach (var row in current) row.PrerequisiteCourseId = null;
        await db.SaveChangesAsync(ct); // EF không biết khóa ngoại kép nên không tự sắp thứ tự UPDATE trước DELETE
        db.LearningPathCourses.RemoveRange(current.Where(r => !ids.Contains(r.CourseId)));
        await db.SaveChangesAsync(ct);

        for (var i = 0; i < items.Length; i++)
        {
            var item = items[i];
            var row = current.FirstOrDefault(r => r.CourseId == item.CourseId);
            if (row is null)
            {
                row = new LearningPathCourse { LearningPathId = id, CourseId = item.CourseId };
                db.LearningPathCourses.Add(row);
            }
            row.SortOrder = i + 1;
            row.IsRequired = item.IsRequired;
            row.AcceptPriorResult = item.AcceptPriorResult;
        }
        await db.SaveChangesAsync(ct);
        // Tiên quyết đặt sau khi mọi dòng đã có trong CSDL
        foreach (var item in items.Where(i => i.PrerequisiteCourseId is not null))
            db.LearningPathCourses.Local.Single(r => r.LearningPathId == id && r.CourseId == item.CourseId)
                .PrerequisiteCourseId = item.PrerequisiteCourseId;
        audit.Log("PATH_COURSES", "LearningPath", id,
            data: items.Select(i => new { courses[i.CourseId].Code, i.IsRequired, i.PrerequisiteCourseId, i.AcceptPriorResult }));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>Áp dụng (từ Nháp hoặc khôi phục sau khi ngừng): mọi khóa phải đang công bố và có bản xuất bản.</summary>
    [HttpPost("{id:int}/activate")]
    public async Task<PathDetail> Activate(int id, CancellationToken ct)
    {
        var p = await Load(id, ct);
        if (p.Status == PathStatus.Active) return await Get(id, ct);
        var detail = await Get(id, ct);
        if (detail.ActivationIssues.Length > 0)
            throw new BusinessException("Chương trình chưa đủ điều kiện áp dụng.", StatusCodes.Status422UnprocessableEntity,
                "PATH_INVALID", detail.ActivationIssues.Select(m => new { message = m }).ToArray());
        var restore = p.Status == PathStatus.Archived;
        p.Status = PathStatus.Active;
        audit.Log(restore ? "PATH_RESTORE" : "PATH_ACTIVATE", "LearningPath", id);
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>Ngừng áp dụng: không giao mới được; người đã được giao vẫn học tiếp.</summary>
    [HttpPost("{id:int}/archive")]
    public async Task<PathDetail> Archive(int id, CancellationToken ct)
    {
        var p = await Load(id, ct);
        if (p.Status != PathStatus.Archived)
        {
            p.Status = PathStatus.Archived;
            audit.Log("PATH_ARCHIVE", "LearningPath", id);
            await db.SaveChangesAsync(ct);
        }
        return await Get(id, ct);
    }

    private async Task<LearningPath> Load(int id, CancellationToken ct) =>
        await db.LearningPaths.SingleOrDefaultAsync(p => p.LearningPathId == id, ct)
        ?? throw new BusinessException("Không tìm thấy chương trình đào tạo.", StatusCodes.Status404NotFound);

    private Task<int> AssignedCountAsync(int id, CancellationToken ct) =>
        db.TrainingAssignments.CountAsync(t => t.LearningPathId == id && t.Status == AssignmentStatus.Active, ct);

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
