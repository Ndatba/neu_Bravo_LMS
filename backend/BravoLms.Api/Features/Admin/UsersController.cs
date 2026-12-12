using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Admin;

public record UserListItem(int UserId, string EmployeeCode, string Username, string FullName, string Email,
    int DepartmentId, string DepartmentName, int? PositionId, string? PositionName, string Status,
    bool IsTemporarilyLocked, DateTime? LastLoginAt, string[] Roles, DateOnly? HireDate);

public class UserQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    /// <summary>Tìm theo mã NV, tên đăng nhập, họ tên, email.</summary>
    public string? Q { get; set; }
    public int? DepartmentId { get; set; }
    public string? Role { get; set; }
    public string? Status { get; set; }
}

public record CreateUserRequest(
    [Required, MaxLength(20)] string EmployeeCode,
    [Required, MaxLength(50)] string Username,
    [Required, MaxLength(150)] string FullName,
    [Required, EmailAddress, MaxLength(150)] string Email,
    int DepartmentId,
    int? PositionId,
    [Required] string[] Roles,
    [Required, MaxLength(128)] string InitialPassword,
    DateOnly? HireDate = null);

public record UpdateUserRequest(
    [Required, MaxLength(20)] string EmployeeCode,
    [Required, MaxLength(150)] string FullName,
    [Required, EmailAddress, MaxLength(150)] string Email,
    int DepartmentId,
    int? PositionId,
    DateOnly? HireDate = null);

public record SetRolesRequest([Required] string[] Roles);

public record LockUserRequest([MaxLength(500)] string? Reason);

public record ResetPasswordRequest([Required, MaxLength(128)] string NewPassword);

/// <summary>FR01-06 Quản lý tài khoản, FR01-08 Vai trò. Chỉ QTH. Không xóa tài khoản: khóa để giữ lịch sử học tập.</summary>
[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = RoleCodes.Admin)]
public partial class UsersController(AppDbContext db, ScopeService scope, IPasswordHasher<User> hasher,
    AuditService audit) : ControllerBase
{
    [GeneratedRegex("^[a-z0-9._-]{3,50}$")]
    private static partial Regex UsernamePattern();

    [HttpGet]
    public async Task<PagedResult<UserListItem>> List([FromQuery] UserQuery f, CancellationToken ct)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var kw = f.Q.Trim();
            query = query.Where(u => u.EmployeeCode.Contains(kw) || u.Username.Contains(kw)
                                     || u.FullName.Contains(kw) || u.Email.Contains(kw));
        }
        if (f.DepartmentId is { } dep) query = query.Where(u => u.DepartmentId == dep);
        if (!string.IsNullOrWhiteSpace(f.Role)) query = query.Where(u => u.Roles.Any(r => r.RoleCode == f.Role));
        if (!string.IsNullOrWhiteSpace(f.Status)) query = query.Where(u => u.Status == f.Status);

        return await Project(query.OrderBy(u => u.EmployeeCode)).ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserListItem>> Get(int id, CancellationToken ct) =>
        await Project(db.Users.AsNoTracking().Where(u => u.UserId == id)).SingleOrDefaultAsync(ct)
        ?? throw NotFoundError();

    [HttpPost]
    public async Task<ActionResult<UserListItem>> Create(CreateUserRequest req, CancellationToken ct)
    {
        var username = req.Username.Trim().ToLowerInvariant();
        if (!UsernamePattern().IsMatch(username))
            throw new BusinessException("Tên đăng nhập 3–50 ký tự, chỉ gồm chữ thường không dấu, số và . _ -");
        var roles = NormalizeRoles(req.Roles);
        if (PasswordPolicy.Validate(req.InitialPassword, username) is { } pwError) throw new BusinessException(pwError);

        var user = new User { Username = username, PasswordChangedAt = Clock.UtcNowSeconds() };
        await ApplyAsync(user, req.EmployeeCode, req.FullName, req.Email, req.DepartmentId, req.PositionId, req.HireDate, ct);
        if (await db.Users.AnyAsync(u => u.Username == username, ct))
            throw new BusinessException("Tên đăng nhập đã tồn tại.", StatusCodes.Status409Conflict);

        user.PasswordHash = hasher.HashPassword(user, req.InitialPassword);
        user.Roles = roles.Select(r => new UserRole { RoleCode = r, GrantedBy = scope.UserId, GrantedAt = DateTime.UtcNow }).ToList();
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        audit.Log("USER_CREATE", "User", user.UserId, data: new { user.EmployeeCode, user.Username, roles });
        await db.SaveChangesAsync(ct);
        var dto = (await Get(user.UserId, ct)).Value!;
        return CreatedAtAction(nameof(Get), new { id = user.UserId }, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserListItem>> Update(int id, UpdateUserRequest req, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.UserId == id, ct) ?? throw NotFoundError();
        var before = new { user.EmployeeCode, user.FullName, user.Email, user.DepartmentId, user.PositionId, user.HireDate };
        await ApplyAsync(user, req.EmployeeCode, req.FullName, req.Email, req.DepartmentId, req.PositionId, req.HireDate, ct);
        audit.Log("USER_UPDATE", "User", id,
            data: new { before, after = new { user.EmployeeCode, user.FullName, user.Email, user.DepartmentId, user.PositionId, user.HireDate } });
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>Gán/thu hồi vai trò bằng cách đặt lại toàn bộ danh sách. Ghi nhật ký từng vai trò thêm/bớt.</summary>
    [HttpPut("{id:int}/roles")]
    public async Task<ActionResult<UserListItem>> SetRoles(int id, SetRolesRequest req, CancellationToken ct)
    {
        var user = await db.Users.Include(u => u.Roles).SingleOrDefaultAsync(u => u.UserId == id, ct) ?? throw NotFoundError();
        var roles = NormalizeRoles(req.Roles);
        var current = user.Roles.Select(r => r.RoleCode).ToHashSet();
        var added = roles.Except(current).ToArray();
        var removed = current.Except(roles).ToArray();

        if (removed.Contains(RoleCodes.Admin))
        {
            if (id == scope.UserId)
                throw new BusinessException("Không thể tự thu hồi vai trò Quản trị hệ thống của chính mình.");
            await EnsureAnotherActiveAdminAsync(id, ct);
        }

        user.Roles.RemoveAll(r => removed.Contains(r.RoleCode));
        foreach (var r in added)
            user.Roles.Add(new UserRole { UserId = id, RoleCode = r, GrantedBy = scope.UserId, GrantedAt = DateTime.UtcNow });
        foreach (var r in added) audit.Log("ROLE_GRANT", "User", id, note: r);
        foreach (var r in removed) audit.Log("ROLE_REVOKE", "User", id, note: r);
        // Vai trò nằm trong cookie; Program.cs (OnValidatePrincipal) so với CSDL nên phiên cũ hết hiệu lực ở yêu cầu kế tiếp
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    [HttpPost("{id:int}/lock")]
    public async Task<ActionResult<UserListItem>> Lock(int id, LockUserRequest req, CancellationToken ct)
    {
        if (id == scope.UserId) throw new BusinessException("Không thể tự khóa tài khoản của chính mình.");
        var user = await db.Users.Include(u => u.Roles).SingleOrDefaultAsync(u => u.UserId == id, ct) ?? throw NotFoundError();
        if (user.Status == UserStatus.Locked) throw new BusinessException("Tài khoản đã bị khóa.");
        if (user.Roles.Any(r => r.RoleCode == RoleCodes.Admin)) await EnsureAnotherActiveAdminAsync(id, ct);

        user.Status = UserStatus.Locked;
        audit.Log("USER_LOCK", "User", id, note: req.Reason);
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>Mở khóa: kích hoạt lại tài khoản bị khóa và xóa khóa tạm do đăng nhập sai.</summary>
    [HttpPost("{id:int}/unlock")]
    public async Task<ActionResult<UserListItem>> Unlock(int id, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.UserId == id, ct) ?? throw NotFoundError();
        if (user.Status == UserStatus.Active && !LoginGuard.IsTemporarilyLocked(user, DateTime.UtcNow))
            throw new BusinessException("Tài khoản đang hoạt động bình thường.");
        user.Status = UserStatus.Active;
        user.LockoutUntil = null;
        user.FailedLoginCount = 0;
        audit.Log("USER_UNLOCK", "User", id);
        await db.SaveChangesAsync(ct);
        return await Get(id, ct);
    }

    /// <summary>QTH đặt lại mật khẩu (không gửi email trong phạm vi hiện tại). Mọi phiên của người dùng bị thu hồi.</summary>
    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordRequest req, CancellationToken ct)
    {
        if (id == scope.UserId) throw new BusinessException("Hãy dùng chức năng Đổi mật khẩu cho tài khoản của bạn.");
        var user = await db.Users.SingleOrDefaultAsync(u => u.UserId == id, ct) ?? throw NotFoundError();
        if (PasswordPolicy.Validate(req.NewPassword, user.Username) is { } error) throw new BusinessException(error);
        user.PasswordHash = hasher.HashPassword(user, req.NewPassword);
        user.PasswordChangedAt = Clock.UtcNowSeconds();
        user.LockoutUntil = null;
        user.FailedLoginCount = 0;
        audit.Log("PASSWORD_RESET", "User", id);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ───────── hỗ trợ ─────────

    private static IQueryable<UserListItem> Project(IQueryable<User> q)
    {
        var now = DateTime.UtcNow;
        return q.Select(u => new UserListItem(u.UserId, u.EmployeeCode, u.Username, u.FullName, u.Email,
            u.DepartmentId, u.Department!.Name, u.PositionId, u.Position!.Name, u.Status,
            u.LockoutUntil != null && u.LockoutUntil > now, u.LastLoginAt,
            u.Roles.OrderBy(r => r.RoleCode).Select(r => r.RoleCode).ToArray(), u.HireDate));
    }

    private async Task ApplyAsync(User user, string employeeCode, string fullName, string email, int departmentId,
        int? positionId, DateOnly? hireDate, CancellationToken ct)
    {
        var code = employeeCode.Trim().ToUpperInvariant();
        var mail = email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.EmployeeCode == code && u.UserId != user.UserId, ct))
            throw new BusinessException("Mã nhân viên đã tồn tại.", StatusCodes.Status409Conflict);
        if (await db.Users.AnyAsync(u => u.Email == mail && u.UserId != user.UserId, ct))
            throw new BusinessException("Email đã được dùng cho tài khoản khác.", StatusCodes.Status409Conflict);
        // Cho phép giữ nguyên phòng ban/chức danh đã ngừng dùng, nhưng không chọn mới vào đơn vị đã ngừng
        if (departmentId != user.DepartmentId && !await db.Departments.AnyAsync(d => d.DepartmentId == departmentId && d.IsActive, ct))
            throw new BusinessException("Phòng ban không tồn tại hoặc đã ngừng sử dụng.");
        if (positionId is { } pos && pos != user.PositionId && !await db.Positions.AnyAsync(p => p.PositionId == pos && p.IsActive, ct))
            throw new BusinessException("Chức danh không tồn tại hoặc đã ngừng sử dụng.");

        user.EmployeeCode = code;
        user.FullName = fullName.Trim();
        user.Email = mail;
        user.DepartmentId = departmentId;
        user.PositionId = positionId;
        user.HireDate = hireDate;
    }

    private static string[] NormalizeRoles(string[] roles)
    {
        var set = roles.Select(r => r.Trim().ToUpperInvariant()).Distinct().ToArray();
        if (set.Length == 0) throw new BusinessException("Tài khoản cần ít nhất một vai trò.");
        if (set.FirstOrDefault(r => !RoleCodes.All.Contains(r)) is { } bad)
            throw new BusinessException($"Vai trò không hợp lệ: {bad}.");
        return set;
    }

    /// <summary>Luôn giữ ít nhất một QTH đang hoạt động ngoài tài khoản đang bị thay đổi.</summary>
    private async Task EnsureAnotherActiveAdminAsync(int exceptUserId, CancellationToken ct)
    {
        var others = await db.Users.AnyAsync(u => u.UserId != exceptUserId && u.Status == UserStatus.Active
                                                  && u.Roles.Any(r => r.RoleCode == RoleCodes.Admin), ct);
        if (!others) throw new BusinessException("Hệ thống phải còn ít nhất một tài khoản Quản trị hệ thống đang hoạt động.");
    }

    private static BusinessException NotFoundError() =>
        new("Không tìm thấy tài khoản.", StatusCodes.Status404NotFound);
}
