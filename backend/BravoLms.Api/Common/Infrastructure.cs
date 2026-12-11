using System.Reflection;
using System.Security.Claims;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BravoLms.Api.Common;

// ───────────── Người dùng hiện tại ─────────────

public interface ICurrentUser
{
    int? UserId { get; }
    bool IsInRole(string roleCode);
    string? IpAddress { get; }
}

public class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    private ClaimsPrincipal? Principal => http.HttpContext?.User;

    public int? UserId =>
        int.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public bool IsInRole(string roleCode) => Principal?.IsInRole(roleCode) ?? false;

    public string? IpAddress => http.HttpContext?.Connection.RemoteIpAddress?.ToString();
}

// ───────────── Tự điền cột theo dõi (mục 1.2 đặc tả CSDL) ─────────────

public class AuditingInterceptor(ICurrentUser currentUser) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Stamp(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Stamp(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Stamp(DbContext? db)
    {
        if (db is null) return;
        var now = DateTime.UtcNow;
        foreach (var entry in db.ChangeTracker.Entries<Auditable>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.CreatedBy ??= currentUser.UserId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Entity.UpdatedBy = currentUser.UserId;
            }
        }
    }
}

// ───────────── Nhật ký hoạt động (NFR-S11) ─────────────

public class AuditService(AppDbContext db, ICurrentUser currentUser)
{
    /// <summary>Thêm một dòng AuditLogs vào DbContext; được lưu cùng SaveChanges của thao tác nghiệp vụ.</summary>
    public void Log(string action, string entityType, long? entityId = null, string? note = null,
        object? data = null, int? userId = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId ?? currentUser.UserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Note = note,
            DataJson = data is null ? null : System.Text.Json.JsonSerializer.Serialize(data),
            IpAddress = currentUser.IpAddress,
            CreatedAt = DateTime.UtcNow,
        });
    }
}

// ───────────── Lỗi nghiệp vụ → ProblemDetails (NFR-R05) ─────────────

/// <summary>Lỗi nghiệp vụ có thông điệp hiển thị được cho người dùng.</summary>
public class BusinessException(string message, int statusCode = StatusCodes.Status400BadRequest, string? code = null,
    object? issues = null) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string? Code { get; } = code;
    /// <summary>Danh sách lỗi chi tiết (vd. lỗi cấu hình khi gửi duyệt), trả trong ProblemDetails.issues.</summary>
    public object? Issues { get; } = issues;
}

public class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger, IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, title, detail) = ex switch
        {
            BusinessException b => (b.StatusCode, "Không thực hiện được thao tác", b.Message),
            DbUpdateException { InnerException: Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 } } =>
                (StatusCodes.Status409Conflict, "Dữ liệu bị trùng", "Bản ghi đã tồn tại hoặc vi phạm ràng buộc duy nhất."),
            DbUpdateException { InnerException: Microsoft.Data.SqlClient.SqlException { Number: 547 } } =>
                (StatusCodes.Status409Conflict, "Dữ liệu không hợp lệ", "Dữ liệu vi phạm ràng buộc tham chiếu hoặc điều kiện kiểm tra."),
            _ => (StatusCodes.Status500InternalServerError, "Lỗi hệ thống", "Đã có lỗi xảy ra. Vui lòng thử lại sau."),
        };
        if (status >= 500) logger.LogError(ex, "Unhandled exception");
        else logger.LogInformation("Business error {Status}: {Message}", status, ex.Message);

        ctx.Response.StatusCode = status;
        var pd = new ProblemDetails { Status = status, Title = title, Detail = detail };
        if (ex is BusinessException { Code: not null } be) pd.Extensions["code"] = be.Code;
        if (ex is BusinessException { Issues: not null } bi) pd.Extensions["issues"] = bi.Issues;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = ctx, ProblemDetails = pd, Exception = ex });
    }
}

// ───────────── Phân trang (NFR-U07) ─────────────

public record PageQuery(int Page = 1, int PageSize = 20)
{
    public int SafePage => Page < 1 ? 1 : Page;
    public int SafePageSize => PageSize is < 1 or > 200 ? 20 : PageSize;
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public static class PagingExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, PageQuery q, CancellationToken ct = default)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip((q.SafePage - 1) * q.SafePageSize).Take(q.SafePageSize).ToListAsync(ct);
        return new PagedResult<T>(items, total, q.SafePage, q.SafePageSize);
    }
}

// ───────────── Đọc script SQL nhúng (Data/Sql/*.sql) ─────────────

public static class SqlScripts
{
    public static string Read(string fileName)
    {
        var asm = Assembly.GetExecutingAssembly();
        var name = asm.GetManifestResourceNames().Single(n => n.EndsWith("." + fileName, StringComparison.Ordinal));
        using var stream = asm.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

// ───────────── OpenAPI: thuộc tính không nullable → required ─────────────

public class RequireNonNullableSchemaFilter : Swashbuckle.AspNetCore.SwaggerGen.ISchemaFilter
{
    public void Apply(Microsoft.OpenApi.Models.OpenApiSchema schema, Swashbuckle.AspNetCore.SwaggerGen.SchemaFilterContext context)
    {
        if (schema.Properties is null) return;
        foreach (var (name, prop) in schema.Properties)
            if (!prop.Nullable) schema.Required.Add(name);
    }
}
