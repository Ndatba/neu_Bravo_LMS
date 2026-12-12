using System.Security.Claims;

namespace BravoLms.Api.Common;

/// <summary>
/// Vai trò đang sử dụng (đặc tả điều hướng 1.1): giao diện gửi header <c>X-Active-Role</c>; yêu cầu chỉ được xét quyền
/// bằng đúng vai trò đó. Header chỉ <b>thu hẹp</b> quyền: vai trò không được cấp thì từ chối, không có header thì giữ mọi vai trò
/// (liên kết tải tệp, mở tệp trực tiếp). Cookie phiên không đổi.
/// </summary>
public static class ActiveRole
{
    public const string Header = "X-Active-Role";

    public static IApplicationBuilder UseActiveRole(this IApplicationBuilder app) => app.Use(async (ctx, next) =>
    {
        var role = ctx.Request.Headers[Header].ToString();
        if (role.Length > 0 && ctx.User.Identity is { IsAuthenticated: true } identity)
        {
            if (!ctx.User.IsInRole(role))
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                await ctx.Response.WriteAsJsonAsync(new
                {
                    status = 403, title = "Không có quyền", code = "ROLE_NOT_GRANTED",
                    detail = "Tài khoản không được cấp vai trò đang chọn. Hãy tải lại trang.",
                });
                return;
            }
            var claims = ctx.User.Claims.Where(c => c.Type != ClaimTypes.Role || c.Value == role);
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(claims, identity.AuthenticationType));
        }
        await next();
    });
}
