using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Admin;

public record DepartmentDto(int DepartmentId, string Code, string Name, int? ParentId, bool IsActive, int UserCount);

public record SaveDepartmentRequest(
    [Required, MaxLength(20)] string Code,
    [Required, MaxLength(200)] string Name,
    int? ParentId,
    bool IsActive = true);

public record PositionDto(int PositionId, string Code, string Name, bool IsActive, int UserCount);

public record SavePositionRequest([Required, MaxLength(20)] string Code, [Required, MaxLength(150)] string Name, bool IsActive = true);

/// <summary>
/// FR01-07 Cơ cấu tổ chức. Đọc: mọi người dùng đã đăng nhập (ô chọn phòng ban/chức danh ở các màn hình khác).
/// Ghi: chỉ QTH. Không có thao tác xóa — danh mục đang được tham chiếu chỉ được ngừng sử dụng.
/// </summary>
[ApiController]
[Route("api/org")]
[Authorize]
public class OrgController(AppDbContext db, AuditService audit) : ControllerBase
{
    // ───────── Phòng ban (cây theo ParentId) ─────────

    [HttpGet("departments")]
    public async Task<List<DepartmentDto>> Departments([FromQuery] bool includeInactive = false, CancellationToken ct = default) =>
        await db.Departments.AsNoTracking()
            .Where(d => includeInactive || d.IsActive)
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.DepartmentId, d.Code, d.Name, d.ParentId, d.IsActive,
                db.Users.Count(u => u.DepartmentId == d.DepartmentId && u.Status == UserStatus.Active)))
            .ToListAsync(ct);

    [HttpPost("departments")]
    [Authorize(Roles = RoleCodes.Admin)]
    public async Task<DepartmentDto> CreateDepartment(SaveDepartmentRequest req, CancellationToken ct)
    {
        var d = new Department();
        await ApplyAsync(d, req, ct);
        db.Departments.Add(d);
        await db.SaveChangesAsync(ct);
        audit.Log("DEPARTMENT_CREATE", "Department", d.DepartmentId, data: new { d.Code, d.Name, d.ParentId });
        await db.SaveChangesAsync(ct);
        return await GetDepartment(d.DepartmentId, ct);
    }

    [HttpPut("departments/{id:int}")]
    [Authorize(Roles = RoleCodes.Admin)]
    public async Task<DepartmentDto> UpdateDepartment(int id, SaveDepartmentRequest req, CancellationToken ct)
    {
        var d = await db.Departments.SingleOrDefaultAsync(x => x.DepartmentId == id, ct)
                ?? throw new BusinessException("Không tìm thấy phòng ban.", StatusCodes.Status404NotFound);
        var before = new { d.Code, d.Name, d.ParentId, d.IsActive };
        await ApplyAsync(d, req, ct);
        audit.Log(before.IsActive && !d.IsActive ? "DEPARTMENT_DEACTIVATE" : "DEPARTMENT_UPDATE", "Department", id,
            data: new { before, after = new { d.Code, d.Name, d.ParentId, d.IsActive } });
        await db.SaveChangesAsync(ct);
        return await GetDepartment(id, ct);
    }

    private async Task ApplyAsync(Department d, SaveDepartmentRequest req, CancellationToken ct)
    {
        var code = req.Code.Trim().ToUpperInvariant();
        if (await db.Departments.AnyAsync(x => x.Code == code && x.DepartmentId != d.DepartmentId, ct))
            throw new BusinessException("Mã phòng ban đã tồn tại.", StatusCodes.Status409Conflict);

        if (req.ParentId is { } parentId)
        {
            if (parentId == d.DepartmentId) throw new BusinessException("Phòng ban không thể là cấp trên của chính nó.");
            var all = await db.Departments.AsNoTracking().Select(x => new { x.DepartmentId, x.ParentId, x.IsActive }).ToListAsync(ct);
            var parent = all.FirstOrDefault(x => x.DepartmentId == parentId)
                         ?? throw new BusinessException("Phòng ban cấp trên không tồn tại.");
            if (!parent.IsActive && parentId != d.ParentId) throw new BusinessException("Phòng ban cấp trên đã ngừng sử dụng.");
            // Chặn vòng lặp: đi ngược từ cấp trên mới, không được gặp lại phòng ban đang sửa
            for (int? cur = parentId, guard = 0; cur is not null && guard < 100; guard++)
            {
                if (cur == d.DepartmentId) throw new BusinessException("Không thể chọn phòng ban cấp dưới làm cấp trên.");
                cur = all.First(x => x.DepartmentId == cur).ParentId;
            }
        }

        if (d.DepartmentId != 0 && d.IsActive && !req.IsActive)
        {
            if (await db.Users.AnyAsync(u => u.DepartmentId == d.DepartmentId && u.Status == UserStatus.Active, ct))
                throw new BusinessException("Phòng ban còn nhân viên đang hoạt động; hãy chuyển nhân viên trước khi ngừng sử dụng.");
            if (await db.Departments.AnyAsync(x => x.ParentId == d.DepartmentId && x.IsActive, ct))
                throw new BusinessException("Phòng ban còn đơn vị cấp dưới đang sử dụng.");
        }

        d.Code = code;
        d.Name = req.Name.Trim();
        d.ParentId = req.ParentId;
        d.IsActive = req.IsActive;
    }

    private Task<DepartmentDto> GetDepartment(int id, CancellationToken ct) =>
        db.Departments.AsNoTracking().Where(d => d.DepartmentId == id)
            .Select(d => new DepartmentDto(d.DepartmentId, d.Code, d.Name, d.ParentId, d.IsActive,
                db.Users.Count(u => u.DepartmentId == d.DepartmentId && u.Status == UserStatus.Active)))
            .SingleAsync(ct);

    // ───────── Chức danh ─────────

    [HttpGet("positions")]
    public async Task<List<PositionDto>> Positions([FromQuery] bool includeInactive = false, CancellationToken ct = default) =>
        await db.Positions.AsNoTracking()
            .Where(p => includeInactive || p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new PositionDto(p.PositionId, p.Code, p.Name, p.IsActive,
                db.Users.Count(u => u.PositionId == p.PositionId && u.Status == UserStatus.Active)))
            .ToListAsync(ct);

    [HttpPost("positions")]
    [Authorize(Roles = RoleCodes.Admin)]
    public async Task<PositionDto> CreatePosition(SavePositionRequest req, CancellationToken ct)
    {
        var p = new Position();
        await ApplyAsync(p, req, ct);
        db.Positions.Add(p);
        await db.SaveChangesAsync(ct);
        audit.Log("POSITION_CREATE", "Position", p.PositionId, data: new { p.Code, p.Name });
        await db.SaveChangesAsync(ct);
        return await GetPosition(p.PositionId, ct);
    }

    [HttpPut("positions/{id:int}")]
    [Authorize(Roles = RoleCodes.Admin)]
    public async Task<PositionDto> UpdatePosition(int id, SavePositionRequest req, CancellationToken ct)
    {
        var p = await db.Positions.SingleOrDefaultAsync(x => x.PositionId == id, ct)
                ?? throw new BusinessException("Không tìm thấy chức danh.", StatusCodes.Status404NotFound);
        var before = new { p.Code, p.Name, p.IsActive };
        await ApplyAsync(p, req, ct);
        audit.Log("POSITION_UPDATE", "Position", id, data: new { before, after = new { p.Code, p.Name, p.IsActive } });
        await db.SaveChangesAsync(ct);
        return await GetPosition(id, ct);
    }

    private async Task ApplyAsync(Position p, SavePositionRequest req, CancellationToken ct)
    {
        var code = req.Code.Trim().ToUpperInvariant();
        if (await db.Positions.AnyAsync(x => x.Code == code && x.PositionId != p.PositionId, ct))
            throw new BusinessException("Mã chức danh đã tồn tại.", StatusCodes.Status409Conflict);
        // Ngừng sử dụng chức danh không ảnh hưởng nhân viên đang giữ; chỉ ẩn khỏi danh sách chọn
        p.Code = code;
        p.Name = req.Name.Trim();
        p.IsActive = req.IsActive;
    }

    private Task<PositionDto> GetPosition(int id, CancellationToken ct) =>
        db.Positions.AsNoTracking().Where(p => p.PositionId == id)
            .Select(p => new PositionDto(p.PositionId, p.Code, p.Name, p.IsActive,
                db.Users.Count(u => u.PositionId == p.PositionId && u.Status == UserStatus.Active)))
            .SingleAsync(ct);
}
