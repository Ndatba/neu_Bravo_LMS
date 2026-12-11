using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Auth;

public record LoginRequest([Required, MaxLength(50)] string Username, [Required, MaxLength(200)] string Password);

public record MeResponse(int UserId, string Username, string FullName, string EmployeeCode, string Email, string? DepartmentName,
    string? PositionName, string[] Roles);

/// <summary>FR01-01, FR01-02. Phiên đăng nhập bằng cookie HttpOnly; thay đổi dữ liệu cần header X-XSRF-TOKEN.</summary>
[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, IPasswordHasher<User> hasher, IAntiforgery antiforgery,
    AuditService audit, IConfiguration config) : ControllerBase
{
    public const string IssuedAtClaim = "issued_at";

    /// <summary>Cấp token chống CSRF (cookie XSRF-TOKEN). Gọi khi tải ứng dụng.</summary>
    [HttpGet("csrf")]
    [AllowAnonymous]
    public IActionResult Csrf()
    {
        IssueCsrfCookie(HttpContext, antiforgery);
        return NoContent();
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<MeResponse>> Login(LoginRequest req, CancellationToken ct)
    {
        var maxFailed = config.GetValue("Security:MaxFailedLogins", 5);
        var lockoutMinutes = config.GetValue("Security:LockoutMinutes", 15);
        const string invalid = "Tên đăng nhập hoặc mật khẩu không đúng.";

        var user = await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Username == req.Username, ct);
        var now = DateTime.UtcNow;

        if (user is null)
        {
            audit.Log("LOGIN_FAILED", "User", note: "Không tồn tại tên đăng nhập");
            await db.SaveChangesAsync(ct);
            throw new BusinessException(invalid, StatusCodes.Status401Unauthorized);
        }
        if (user.Status != UserStatus.Active)
            throw new BusinessException("Tài khoản đã bị khóa. Vui lòng liên hệ quản trị hệ thống.", StatusCodes.Status403Forbidden);
        if (LoginGuard.IsTemporarilyLocked(user, now))
            throw new BusinessException("Tài khoản tạm khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau.", StatusCodes.Status403Forbidden);

        if (hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password) == PasswordVerificationResult.Failed)
        {
            var locked = LoginGuard.RegisterFailure(user, now, maxFailed, lockoutMinutes);
            audit.Log(locked ? "LOGIN_LOCKOUT" : "LOGIN_FAILED", "User", user.UserId, userId: user.UserId);
            await db.SaveChangesAsync(ct);
            throw new BusinessException(invalid, StatusCodes.Status401Unauthorized);
        }

        LoginGuard.RegisterSuccess(user, now);
        audit.Log("LOGIN", "User", user.UserId, userId: user.UserId);
        await db.SaveChangesAsync(ct);

        await SignInAsync(HttpContext, antiforgery, user.UserId, user.Username, user.Roles.Select(r => r.RoleCode), now);
        return await LoadMeAsync(db, user.UserId, ct);
    }

    /// <summary>Tạo cookie phiên và cấp lại token CSRF (token gắn với danh tính). Dùng chung khi đăng nhập và đổi mật khẩu.</summary>
    public static async Task SignInAsync(HttpContext http, IAntiforgery antiforgery, int userId, string username,
        IEnumerable<string> roles, DateTime issuedAtUtc)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, username),
            new(IssuedAtClaim, issuedAtUtc.Ticks.ToString()),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        http.User = principal;
        IssueCsrfCookie(http, antiforgery);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        IssueCsrfCookie(HttpContext, antiforgery);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<MeResponse>> Me(CancellationToken ct) =>
        await LoadMeAsync(db, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), ct);

    public static async Task<MeResponse> LoadMeAsync(AppDbContext db, int userId, CancellationToken ct) =>
        await db.Users.Where(u => u.UserId == userId)
            .Select(u => new MeResponse(u.UserId, u.Username, u.FullName, u.EmployeeCode, u.Email,
                u.Department!.Name, u.Position!.Name, u.Roles.Select(r => r.RoleCode).ToArray()))
            .SingleAsync(ct);

    public static void IssueCsrfCookie(HttpContext http, IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(http);
        http.Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false, // trình duyệt cần đọc để gửi lại qua header
            SameSite = SameSiteMode.Strict,
            Secure = http.Request.IsHttps,
            Path = "/",
        });
    }
}
