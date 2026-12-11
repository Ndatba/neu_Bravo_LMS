using BravoLms.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Platform;

public record HealthResponse(string Status, bool Database, DateTime ServerTimeUtc);

[ApiController]
[Route("api")]
public class PlatformController(AppDbContext db) : ControllerBase
{
    /// <summary>Kiểm tra ứng dụng và kết nối CSDL.</summary>
    [HttpGet("health")]
    [AllowAnonymous]
    public async Task<HealthResponse> Health(CancellationToken ct)
    {
        var ok = await db.Database.CanConnectAsync(ct);
        return new HealthResponse(ok ? "ok" : "degraded", ok, DateTime.UtcNow);
    }
}
