using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Auth;

public record UpdateProfileRequest([Required, MaxLength(150)] string FullName, [Required, EmailAddress, MaxLength(150)] string Email);

public record ChangePasswordRequest([Required, MaxLength(200)] string CurrentPassword, [Required, MaxLength(200)] string NewPassword);

/// <summary>FR01-03 Hồ sơ cá nhân, FR01-04 Đổi mật khẩu. Người dùng chỉ sửa họ tên, email của chính mình.</summary>
[ApiController]
[Route("api/account")]
[Authorize]
public class AccountController(AppDbContext db, ScopeService scope, IPasswordHasher<User> hasher,
    IAntiforgery antiforgery, AuditService audit) : ControllerBase
{
    [HttpPut("profile")]
    public async Task<ActionResult<MeResponse>> UpdateProfile(UpdateProfileRequest req, CancellationToken ct)
    {
        var user = await db.Users.SingleAsync(u => u.UserId == scope.UserId, ct);
        var email = req.Email.Trim().ToLowerInvariant();
        if (email != user.Email && await db.Users.AnyAsync(u => u.Email == email && u.UserId != user.UserId, ct))
            throw new BusinessException("Email đã được dùng cho tài khoản khác.", StatusCodes.Status409Conflict);

        var before = new { user.FullName, user.Email };
        user.FullName = req.FullName.Trim();
        user.Email = email;
        audit.Log("PROFILE_UPDATE", "User", user.UserId, data: new { before, after = new { user.FullName, user.Email } });
        await db.SaveChangesAsync(ct);
        return await AuthController.LoadMeAsync(db, user.UserId, ct);
    }

    /// <summary>Đổi mật khẩu; các phiên khác của tài khoản bị thu hồi, phiên hiện tại được cấp lại.</summary>
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest req, CancellationToken ct)
    {
        var user = await db.Users.Include(u => u.Roles).SingleAsync(u => u.UserId == scope.UserId, ct);
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, req.CurrentPassword) == PasswordVerificationResult.Failed)
            throw new BusinessException("Mật khẩu hiện tại không đúng.", StatusCodes.Status400BadRequest, "WRONG_PASSWORD");
        if (req.NewPassword == req.CurrentPassword)
            throw new BusinessException("Mật khẩu mới phải khác mật khẩu hiện tại.");
        if (PasswordPolicy.Validate(req.NewPassword, user.Username) is { } error)
            throw new BusinessException(error);

        var now = Clock.UtcNowSeconds();
        user.PasswordHash = hasher.HashPassword(user, req.NewPassword);
        user.PasswordChangedAt = now;
        audit.Log("PASSWORD_CHANGE", "User", user.UserId);
        await db.SaveChangesAsync(ct);

        await AuthController.SignInAsync(HttpContext, antiforgery, user.UserId, user.Username,
            user.Roles.Select(r => r.RoleCode), now);
        return NoContent();
    }
}
