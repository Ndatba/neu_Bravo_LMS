using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Courses;

public record InstructorDto(int UserId, string FullName, string Username, bool IsPrimary);

public record CourseListItem(int CourseId, string Code, string Name, int CategoryId, string CategoryName,
    string DeliveryMode, string Status, int? PublishedVersionNo, int LatestVersionId, int LatestVersionNo,
    string LatestVersionStatus, InstructorDto[] Instructors, int? PublishedVersionId);

public record VersionSummary(int CourseVersionId, int VersionNo, string Status, decimal? EstimatedHours,
    int? DefaultCompletionDays, string? ChangeNote, string? ReviewNote, DateTime? PublishedAt, DateTime CreatedAt);

public record CourseDetail(int CourseId, string Code, string Name, int CategoryId, string CategoryName,
    string DeliveryMode, string? Description, string? Objectives, string? TargetAudience, string Status,
    bool ForumEnabled, bool CanEditInfo, bool CanAssignInstructors, bool DeliveryModeLocked,
    VersionSummary[] Versions, InstructorDto[] Instructors);

public class CourseQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Q { get; set; }
    public int? CategoryId { get; set; }
    public string? DeliveryMode { get; set; }
    public string? Status { get; set; }
    /// <summary>Trạng thái của phiên bản mới nhất (Nháp/Chờ duyệt/Đã xuất bản…).</summary>
    public string? LatestStatus { get; set; }
    /// <summary>Đã có (hoặc chưa có) phiên bản đang xuất bản.</summary>
    public bool? HasPublished { get; set; }
    /// <summary>Giảng viên phụ trách nội dung khóa; <c>0</c> = khóa chưa phân công giảng viên.</summary>
    public int? InstructorId { get; set; }
}

public record CreateCourseRequest(
    [Required, MaxLength(30)] string Code,
    [Required, MaxLength(250)] string Name,
    int CategoryId,
    [Required] string DeliveryMode,
    string? Description,
    string? Objectives,
    [MaxLength(500)] string? TargetAudience,
    [Range(0.1, 9999)] decimal? EstimatedHours,
    [Range(1, 3650)] int? DefaultCompletionDays);

public record UpdateCourseRequest(
    [Required, MaxLength(250)] string Name,
    int CategoryId,
    [Required] string DeliveryMode,
    string? Description,
    string? Objectives,
    [MaxLength(500)] string? TargetAudience,
    bool ForumEnabled = true);

public record InstructorAssignmentItem(int UserId, bool IsPrimary);

public record SetInstructorsRequest([Required] InstructorAssignmentItem[] Instructors);

/// <summary>
/// FR02-02 Tạo khóa đào tạo, FR02-03 Phân công giảng viên. QLĐT thấy mọi khóa; GV chỉ thấy khóa được phân công (BR-05).
/// Tạo khóa → tự tạo phiên bản 1 ở trạng thái Nháp.
/// </summary>
[ApiController]
[Route("api/courses")]
[Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
public class CoursesController(AppDbContext db, ScopeService scope, AuditService audit, Notifier notifier) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<CourseListItem>> List([FromQuery] CourseQuery f, CancellationToken ct)
    {
        var query = VisibleCourses();
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var kw = f.Q.Trim();
            query = query.Where(c => c.Code.Contains(kw) || c.Name.Contains(kw));
        }
        if (f.CategoryId is { } cat) query = query.Where(c => c.CategoryId == cat);
        if (!string.IsNullOrWhiteSpace(f.DeliveryMode)) query = query.Where(c => c.DeliveryMode == f.DeliveryMode);
        if (!string.IsNullOrWhiteSpace(f.Status)) query = query.Where(c => c.Status == f.Status);
        if (!string.IsNullOrWhiteSpace(f.LatestStatus))
            query = query.Where(c => c.Versions.OrderByDescending(v => v.VersionNo).Select(v => v.Status).First() == f.LatestStatus);
        if (f.HasPublished is { } has)
            query = query.Where(c => c.Versions.Any(v => v.Status == VersionStatus.Published) == has);
        if (f.InstructorId is { } ins)
            query = ins == 0
                ? query.Where(c => !db.InstructorAssignments.Any(a => a.CourseId == c.CourseId && a.ClassId == null))
                : query.Where(c => db.InstructorAssignments.Any(a => a.CourseId == c.CourseId && a.ClassId == null && a.UserId == ins));

        var rows = query.OrderBy(c => c.Code).Select(c => new
        {
            c.CourseId, c.Code, c.Name, c.CategoryId,
            CategoryName = db.Categories.Where(x => x.CategoryId == c.CategoryId).Select(x => x.Name).First(),
            c.DeliveryMode, c.Status,
            Published = c.Versions.Where(v => v.Status == VersionStatus.Published).Select(v => new { v.CourseVersionId, v.VersionNo }).FirstOrDefault(),
            Latest = c.Versions.OrderByDescending(v => v.VersionNo).Select(v => new { v.CourseVersionId, v.VersionNo, v.Status }).First(),
        });
        var page = await rows.ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);
        var instructors = await InstructorsOf(page.Items.Select(i => i.CourseId).ToArray(), ct);
        return new PagedResult<CourseListItem>(
            page.Items.Select(i => new CourseListItem(i.CourseId, i.Code, i.Name, i.CategoryId, i.CategoryName, i.DeliveryMode,
                i.Status, i.Published?.VersionNo, i.Latest.CourseVersionId, i.Latest.VersionNo, i.Latest.Status,
                instructors.GetValueOrDefault(i.CourseId, []), i.Published?.CourseVersionId)).ToList(),
            page.Total, page.Page, page.PageSize);
    }

    [HttpGet("{id:int}")]
    public async Task<CourseDetail> Get(int id, CancellationToken ct)
    {
        var c = await VisibleCourses().Include(x => x.Versions).SingleOrDefaultAsync(x => x.CourseId == id, ct)
                ?? throw new BusinessException("Không tìm thấy khóa đào tạo hoặc bạn không phụ trách khóa này.", StatusCodes.Status404NotFound);
        var categoryName = await db.Categories.Where(x => x.CategoryId == c.CategoryId).Select(x => x.Name).SingleAsync(ct);
        var instructors = (await InstructorsOf([id], ct)).GetValueOrDefault(id, []);
        var everPublished = c.Versions.Any(v => v.PublishedAt != null);
        return new CourseDetail(c.CourseId, c.Code, c.Name, c.CategoryId, categoryName, c.DeliveryMode, c.Description,
            c.Objectives, c.TargetAudience, c.Status, c.ForumEnabled,
            CanEditInfo: true, CanAssignInstructors: scope.IsTrainingManager, DeliveryModeLocked: everPublished,
            c.Versions.OrderByDescending(v => v.VersionNo).Select(v => new VersionSummary(v.CourseVersionId, v.VersionNo,
                v.Status, v.EstimatedHours, v.DefaultCompletionDays, v.ChangeNote, v.ReviewNote, v.PublishedAt, v.CreatedAt)).ToArray(),
            instructors);
    }

    [HttpPost]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ActionResult<CourseDetail>> Create(CreateCourseRequest req, CancellationToken ct)
    {
        var code = req.Code.Trim().ToUpperInvariant();
        if (await db.Courses.AnyAsync(c => c.Code == code, ct))
            throw new BusinessException("Mã khóa đào tạo đã tồn tại.", StatusCodes.Status409Conflict);
        await EnsureCategoryAsync(req.CategoryId, null, ct);
        EnsureMode(req.DeliveryMode);

        var course = new Course
        {
            Code = code, Name = req.Name.Trim(), CategoryId = req.CategoryId, DeliveryMode = req.DeliveryMode,
            Description = Clean(req.Description), Objectives = Clean(req.Objectives), TargetAudience = Clean(req.TargetAudience),
        };
        course.Versions.Add(new CourseVersion
        {
            VersionNo = 1, Status = VersionStatus.Draft,
            EstimatedHours = req.EstimatedHours, DefaultCompletionDays = req.DefaultCompletionDays,
        });
        db.Courses.Add(course);
        await db.SaveChangesAsync(ct);
        audit.Log("COURSE_CREATE", "Course", course.CourseId, data: new { course.Code, course.Name, course.DeliveryMode });
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = course.CourseId }, await Get(course.CourseId, ct));
    }

    /// <summary>Sửa thông tin chung (QLĐT hoặc GV phụ trách). Hình thức chỉ đổi được khi khóa chưa từng xuất bản.</summary>
    [HttpPut("{id:int}")]
    public async Task<CourseDetail> Update(int id, UpdateCourseRequest req, CancellationToken ct)
    {
        await scope.EnsureCanManageCourseAsync(id, ct);
        var c = await db.Courses.Include(x => x.Versions).SingleOrDefaultAsync(x => x.CourseId == id, ct)
                ?? throw new BusinessException("Không tìm thấy khóa đào tạo.", StatusCodes.Status404NotFound);
        await EnsureCategoryAsync(req.CategoryId, c.CategoryId, ct);
        EnsureMode(req.DeliveryMode);
        if (req.DeliveryMode != c.DeliveryMode)
        {
            if (c.Versions.Any(v => v.PublishedAt != null))
                throw new BusinessException("Khóa đã xuất bản không đổi được hình thức đào tạo; hãy tạo khóa mới.");
            if (req.DeliveryMode == DeliveryModes.SelfPaced
                && await db.LearningActivities.AnyAsync(a => a.ActivityType == ActivityTypes.Session
                                                             && c.Versions.Select(v => v.CourseVersionId).Contains(a.CourseVersionId), ct))
                throw new BusinessException("Khóa còn hoạt động buổi học; xóa các buổi học trước khi chuyển sang Tự học trực tuyến.");
        }

        var before = new { c.Name, c.CategoryId, c.DeliveryMode };
        c.Name = req.Name.Trim();
        c.CategoryId = req.CategoryId;
        c.DeliveryMode = req.DeliveryMode;
        c.Description = Clean(req.Description);
        c.Objectives = Clean(req.Objectives);
        c.TargetAudience = Clean(req.TargetAudience);
        c.ForumEnabled = req.ForumEnabled;
        audit.Log("COURSE_UPDATE", "Course", id, data: new { before, after = new { c.Name, c.CategoryId, c.DeliveryMode } });
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>Đặt lại danh sách GV phụ trách nội dung (chỉ QLĐT). Tối đa một người phụ trách chính; GV mới nhận thông báo.</summary>
    [HttpPut("{id:int}/instructors")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<CourseDetail> SetInstructors(int id, SetInstructorsRequest req, CancellationToken ct)
    {
        var course = await db.Courses.SingleOrDefaultAsync(c => c.CourseId == id, ct)
                     ?? throw new BusinessException("Không tìm thấy khóa đào tạo.", StatusCodes.Status404NotFound);
        var items = req.Instructors.DistinctBy(i => i.UserId).ToArray();
        if (items.Count(i => i.IsPrimary) > 1) throw new BusinessException("Chỉ chọn một giảng viên phụ trách chính.");

        var ids = items.Select(i => i.UserId).ToArray();
        var valid = await db.Users.Where(u => ids.Contains(u.UserId) && u.Status == UserStatus.Active
                                              && u.Roles.Any(r => r.RoleCode == RoleCodes.Instructor))
            .Select(u => u.UserId).ToListAsync(ct);
        if (ids.Except(valid).Any()) throw new BusinessException("Chỉ phân công được tài khoản đang hoạt động có vai trò Giảng viên.");

        var current = await db.InstructorAssignments.Where(a => a.CourseId == id).ToListAsync(ct);
        var removed = current.Where(a => !ids.Contains(a.UserId)).ToList();
        db.InstructorAssignments.RemoveRange(removed);
        // Bỏ cờ chính trước, lưu, rồi mới đặt người chính mới — tránh vi phạm chỉ mục "một người chính" giữa chừng
        foreach (var a in current) a.IsPrimary = false;
        await db.SaveChangesAsync(ct);

        var added = new List<int>();
        foreach (var item in items)
        {
            var existing = current.FirstOrDefault(a => a.UserId == item.UserId);
            if (existing is not null) existing.IsPrimary = item.IsPrimary;
            else
            {
                db.InstructorAssignments.Add(new InstructorAssignment
                {
                    UserId = item.UserId, CourseId = id, IsPrimary = item.IsPrimary, AssignedBy = scope.UserId,
                });
                added.Add(item.UserId);
            }
        }
        foreach (var uid in added)
        {
            audit.Log("INSTRUCTOR_ASSIGN", "Course", id, note: $"UserId={uid}");
            notifier.Send([uid], NotificationTypes.Assignment,
                $"Bạn được phân công xây dựng nội dung khóa {course.Code} – {course.Name}",
                refType: NotificationRefs.Course, refId: id);
        }
        foreach (var a in removed) audit.Log("INSTRUCTOR_UNASSIGN", "Course", id, note: $"UserId={a.UserId}");
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>Danh sách GV đang hoạt động để chọn khi phân công.</summary>
    [HttpGet("instructor-candidates")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<List<InstructorDto>> InstructorCandidates([FromQuery] string? q, CancellationToken ct)
    {
        var query = db.Users.Where(u => u.Status == UserStatus.Active && u.Roles.Any(r => r.RoleCode == RoleCodes.Instructor));
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(u => u.FullName.Contains(q) || u.Username.Contains(q));
        // Trả đủ danh sách: ô chọn trên giao diện lọc trong số đã tải, cắt bớt là không phân công được người phía sau
        return await query.OrderBy(u => u.FullName)
            .Select(u => new InstructorDto(u.UserId, u.FullName, u.Username, false)).ToListAsync(ct);
    }

    // ───────── hỗ trợ ─────────

    /// <summary>QLĐT: mọi khóa; GV: khóa được phân công nội dung.</summary>
    private IQueryable<Course> VisibleCourses()
    {
        if (scope.IsTrainingManager) return db.Courses;
        var me = scope.UserId;
        return db.Courses.Where(c => db.InstructorAssignments.Any(a => a.CourseId == c.CourseId && a.UserId == me));
    }

    private async Task<Dictionary<int, InstructorDto[]>> InstructorsOf(int[] courseIds, CancellationToken ct) =>
        (await db.InstructorAssignments.Where(a => a.CourseId != null && courseIds.Contains(a.CourseId.Value))
            .Join(db.Users, a => a.UserId, u => u.UserId, (a, u) => new { a.CourseId, u.UserId, u.FullName, u.Username, a.IsPrimary })
            .ToListAsync(ct))
        .GroupBy(x => x.CourseId!.Value)
        .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.IsPrimary).ThenBy(x => x.FullName)
            .Select(x => new InstructorDto(x.UserId, x.FullName, x.Username, x.IsPrimary)).ToArray());

    private async Task EnsureCategoryAsync(int categoryId, int? currentId, CancellationToken ct)
    {
        if (categoryId == currentId) return;
        if (!await db.Categories.AnyAsync(c => c.CategoryId == categoryId && c.CategoryType == CategoryTypes.Course && c.IsActive, ct))
            throw new BusinessException("Danh mục khóa đào tạo không tồn tại hoặc đã ngừng sử dụng.");
    }

    private static void EnsureMode(string mode)
    {
        if (!DeliveryModes.All.Contains(mode)) throw new BusinessException("Hình thức đào tạo không hợp lệ.");
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
