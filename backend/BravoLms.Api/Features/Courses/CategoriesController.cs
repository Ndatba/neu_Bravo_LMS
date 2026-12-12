using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Courses;

public record CategoryDto(int CategoryId, string CategoryType, int? ParentId, string Name, bool IsActive, int UsageCount);

public record SaveCategoryRequest(
    [Required] string CategoryType,
    int? ParentId,
    [Required, MaxLength(200)] string Name,
    bool IsActive = true);

/// <summary>FR02-01 Danh mục đào tạo (khóa đào tạo và tài liệu kho). Đọc: mọi người; ghi: QLĐT. Không xóa, chỉ ngừng dùng.</summary>
[ApiController]
[Route("api/categories")]
[Authorize]
public class CategoriesController(AppDbContext db, AuditService audit) : ControllerBase
{
    [HttpGet]
    public async Task<List<CategoryDto>> List([FromQuery] string type = CategoryTypes.Course,
        [FromQuery] bool includeInactive = false, CancellationToken ct = default) =>
        await Project(db.Categories.AsNoTracking().Where(c => c.CategoryType == type && (includeInactive || c.IsActive))
            .OrderBy(c => c.Name)).ToListAsync(ct);

    [HttpPost]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<CategoryDto> Create(SaveCategoryRequest req, CancellationToken ct)
    {
        var c = new Category { CategoryType = req.CategoryType };
        await ApplyAsync(c, req, ct);
        db.Categories.Add(c);
        await db.SaveChangesAsync(ct);
        audit.Log("CATEGORY_CREATE", "Category", c.CategoryId, data: new { c.CategoryType, c.Name, c.ParentId });
        await db.SaveChangesAsync(ct);
        return await Project(db.Categories.Where(x => x.CategoryId == c.CategoryId)).SingleAsync(ct);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<CategoryDto> Update(int id, SaveCategoryRequest req, CancellationToken ct)
    {
        var c = await db.Categories.SingleOrDefaultAsync(x => x.CategoryId == id, ct)
                ?? throw new BusinessException("Không tìm thấy danh mục.", StatusCodes.Status404NotFound);
        if (req.CategoryType != c.CategoryType) throw new BusinessException("Không đổi được loại danh mục.");
        var before = new { c.Name, c.ParentId, c.IsActive };
        await ApplyAsync(c, req, ct);
        audit.Log("CATEGORY_UPDATE", "Category", id, data: new { before, after = new { c.Name, c.ParentId, c.IsActive } });
        await db.SaveChangesAsync(ct);
        return await Project(db.Categories.Where(x => x.CategoryId == id)).SingleAsync(ct);
    }

    private async Task ApplyAsync(Category c, SaveCategoryRequest req, CancellationToken ct)
    {
        if (!CategoryTypes.All.Contains(req.CategoryType)) throw new BusinessException("Loại danh mục không hợp lệ.");
        var name = req.Name.Trim();
        if (await db.Categories.AnyAsync(x => x.CategoryType == req.CategoryType && x.ParentId == req.ParentId
                                              && x.Name == name && x.CategoryId != c.CategoryId, ct))
            throw new BusinessException("Đã có danh mục cùng tên ở cùng cấp.", StatusCodes.Status409Conflict);

        if (req.ParentId is { } parentId)
        {
            var all = await db.Categories.AsNoTracking().Where(x => x.CategoryType == req.CategoryType)
                .Select(x => new { x.CategoryId, x.ParentId, x.IsActive }).ToListAsync(ct);
            var parent = all.FirstOrDefault(x => x.CategoryId == parentId)
                         ?? throw new BusinessException("Danh mục cấp trên không tồn tại.");
            if (!parent.IsActive && parentId != c.ParentId) throw new BusinessException("Danh mục cấp trên đã ngừng sử dụng.");
            for (int? cur = parentId, guard = 0; cur is not null && guard < 100; guard++)
            {
                if (cur == c.CategoryId) throw new BusinessException("Không thể chọn danh mục con làm cấp trên.");
                cur = all.First(x => x.CategoryId == cur).ParentId;
            }
        }
        if (c.CategoryId != 0 && c.IsActive && !req.IsActive
            && await db.Categories.AnyAsync(x => x.ParentId == c.CategoryId && x.IsActive, ct))
            throw new BusinessException("Danh mục còn danh mục con đang sử dụng.");

        c.Name = name;
        c.ParentId = req.ParentId;
        c.IsActive = req.IsActive;
    }

    private IQueryable<CategoryDto> Project(IQueryable<Category> q) =>
        q.Select(c => new CategoryDto(c.CategoryId, c.CategoryType, c.ParentId, c.Name, c.IsActive,
            c.CategoryType == CategoryTypes.Course
                ? db.Courses.Count(x => x.CategoryId == c.CategoryId)
                : db.Documents.Count(x => x.CategoryId == c.CategoryId)));
}
