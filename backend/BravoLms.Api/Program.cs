using System.Security.Claims;
using System.Threading.RateLimiting;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Data.Seed;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Auth;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
// Không lộ tên máy chủ web trong header (S12 — tự kiểm tra bảo mật)
builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);

// ───── Log (NFR-M06): console + tệp theo ngày trong thư mục logs/ ─────
builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration));

// ───── CSDL ─────
// Bản triển khai không có chuỗi kết nối mặc định: phải đặt biến môi trường ConnectionStrings__Default (NFR-M04)
if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Default")))
    throw new InvalidOperationException("Thiếu chuỗi kết nối. Đặt biến môi trường ConnectionStrings__Default (xem docs/huong-dan-cai-dat.md).");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<AuditingInterceptor>();
builder.Services.AddDbContext<AppDbContext>((sp, o) =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default"))
     .AddInterceptors(sp.GetRequiredService<AuditingInterceptor>()));
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<ScopeService>();
builder.Services.AddScoped<Notifier>();
builder.Services.AddScoped<BravoLms.Api.Features.Courses.VersionAccess>();
builder.Services.AddScoped<BravoLms.Api.Features.Learning.LearningService>();
builder.Services.AddScoped<BravoLms.Api.Features.Learning.QuizService>();
builder.Services.AddScoped<BravoLms.Api.Features.Forum.ForumService>();
builder.Services.AddScoped<BravoLms.Api.Features.Reports.ReportService>();
builder.Services.AddScoped<BravoLms.Api.Features.Reports.ReportExports>();
builder.Services.AddSingleton<FileStorage>();
builder.Services.AddScoped<BravoLms.Api.Features.Documents.DocumentPolicy>();
builder.Services.AddSingleton<BravoLms.Api.Features.Documents.DocumentSearch>();
// Tự chuyển lớp sang "Đang diễn ra" khi tới ngày; tắt khi kiểm thử để trạng thái lớp không đổi giữa chừng
// và đóng lần làm quiz quá giờ (kiểm thử gọi trực tiếp QuizService.ExpireOverdueAsync)
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<BravoLms.Api.Features.Training.ClassLifecycle>();
    builder.Services.AddHostedService<BravoLms.Api.Features.Learning.QuizExpiry>();
    builder.Services.AddHostedService<BravoLms.Api.Features.Learning.Reminders>();
}
// Giới hạn kích thước tải lên theo Storage:MaxUploadMb (kiểm tra lại trong FileStorage)
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
    o.MultipartBodyLengthLimit = builder.Configuration.GetValue("Storage:MaxUploadMb", 500) * 1024L * 1024L);
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// ───── Xác thực bằng cookie (NFR-S02) ─────
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "bravolms.auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromHours(builder.Configuration.GetValue("Security:SessionHours", 8));
        o.SlidingExpiration = true;
        // API trả 401/403 thay vì chuyển hướng tới trang đăng nhập
        o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
        // Thu hồi phiên khi tài khoản bị khóa hoặc đổi mật khẩu sau thời điểm đăng nhập
        o.Events.OnValidatePrincipal = async c =>
        {
            var idText = c.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var issuedText = c.Principal?.FindFirstValue(AuthController.IssuedAtClaim);
            if (!int.TryParse(idText, out var id) || !long.TryParse(issuedText, out var issued))
            {
                c.RejectPrincipal();
                return;
            }
            var db = c.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var u = await db.Users.AsNoTracking().Where(x => x.UserId == id)
                .Select(x => new { x.Status, x.PasswordChangedAt, Roles = x.Roles.Select(r => r.RoleCode).ToList() })
                .SingleOrDefaultAsync();
            // Vai trò trong cookie phải khớp CSDL: QTH gán/thu hồi vai trò → người dùng phải đăng nhập lại
            var cookieRoles = c.Principal!.FindAll(ClaimTypes.Role).Select(x => x.Value).ToHashSet();
            if (u is null || u.Status != UserStatus.Active || (u.PasswordChangedAt?.Ticks ?? 0) > issued
                || !cookieRoles.SetEquals(u.Roles))
                c.RejectPrincipal();
        };
    });
builder.Services.AddAuthorization();

// ───── Chống CSRF (NFR-S08): SPA gửi lại cookie XSRF-TOKEN qua header X-XSRF-TOKEN ─────
builder.Services.AddAntiforgery(o =>
{
    o.HeaderName = "X-XSRF-TOKEN";
    o.Cookie.Name = "bravolms.af";
    o.Cookie.SameSite = SameSiteMode.Strict;
});

// ───── Khóa mã hóa cookie: lưu ra thư mục cố định để phiên đăng nhập còn hiệu lực khi khởi động lại ứng dụng ─────
if (builder.Configuration["Security:KeysPath"] is { Length: > 0 } keysPath)
{
    var dp = builder.Services.AddDataProtection().SetApplicationName("BravoLms").PersistKeysToFileSystem(new DirectoryInfo(keysPath));
    if (OperatingSystem.IsWindows()) dp.ProtectKeysWithDpapi(protectToLocalMachine: true);
}

// ───── Giới hạn thử đăng nhập (NFR-S09) ─────
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("Security:LoginAttemptsPerMinute", 10),
            Window = TimeSpan.FromMinutes(1),
        }));
});

// ───── Lỗi → ProblemDetails (NFR-R05) ─────
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new() { Title = "BRAVO LMS API", Version = "v1" });
    // Kiểu non-nullable của C# → bắt buộc trong OpenAPI, để client TypeScript sinh ra có kiểu chính xác
    o.SupportNonNullableReferenceTypes();
    o.SchemaFilter<RequireNonNullableSchemaFilter>();
});

var app = builder.Build();

// ───── Lệnh quản trị chạy một lần khi triển khai: "migrate", "create-admin" (không mở cổng web) ─────
if (DeployCommands.IsCommand(args))
    return await DeployCommands.RunAsync(args, app.Services);

// ───── Tạo/cập nhật CSDL và dữ liệu mẫu (chỉ khi bật cấu hình, mặc định ở Development) ─────
if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (app.Configuration.GetValue("Database:SeedDemoData", false))
    {
        await DevSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>());
        await SeedFiles.EnsureAsync(app.Services.GetRequiredService<FileStorage>());
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();

// ───── Header bảo mật (S12, NFR-S06): chặn đoán kiểu nội dung, nhúng trang từ site khác; CSP cho trang SPA ─────
// CSP chỉ gắn cho trang giao diện (không gắn cho /api — tệp PDF xem trong iframe dùng trình xem PDF của trình duyệt,
// và /swagger dùng script nội tuyến). Ant Design chèn thẻ <style> lúc chạy nên cần 'unsafe-inline' cho style-src.
const string Csp = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; "
                   + "media-src 'self' blob:; font-src 'self' data:; connect-src 'self'; frame-src 'self'; object-src 'none'; "
                   + "base-uri 'self'; form-action 'self'; frame-ancestors 'self'";
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "SAMEORIGIN";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    if (!ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/swagger"))
        h["Content-Security-Policy"] = Csp;
    await next();
});
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles(); // bản build của frontend đặt trong wwwroot khi triển khai
app.UseRateLimiter();
app.UseAuthentication();
app.UseActiveRole();
app.UseAuthorization();

// Kiểm tra token CSRF cho mọi yêu cầu thay đổi dữ liệu tới /api (trừ /api/auth/csrf)
app.Use(async (ctx, next) =>
{
    var m = ctx.Request.Method;
    if (ctx.Request.Path.StartsWithSegments("/api") &&
        !(HttpMethods.IsGet(m) || HttpMethods.IsHead(m) || HttpMethods.IsOptions(m)))
    {
        try
        {
            await ctx.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(ctx);
        }
        catch (AntiforgeryValidationException)
        {
            ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
            await ctx.Response.WriteAsJsonAsync(new
            {
                status = 400, title = "Phiên làm việc không hợp lệ", code = "ANTIFORGERY",
                detail = "Thiếu hoặc sai token chống giả mạo yêu cầu. Hãy tải lại trang.",
            });
            return;
        }
    }
    await next();
});

app.MapControllers();
// Đường dẫn API không tồn tại → 404, không trả trang giao diện
app.Map("/api/{**rest}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Không tìm thấy")).ExcludeFromDescription();
app.MapFallbackToFile("index.html");

app.Run();
return 0;

/// <summary>Cho phép project Tests dùng WebApplicationFactory nếu cần.</summary>
public partial class Program;
