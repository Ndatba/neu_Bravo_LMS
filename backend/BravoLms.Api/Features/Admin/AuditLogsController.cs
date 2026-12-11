using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Admin;

public record AuditLogItem(long AuditLogId, DateTime CreatedAt, int? UserId, string? Username, string? FullName,
    string Action, string EntityType, long? EntityId, string? Note, string? DataJson, string? IpAddress);

public class AuditLogQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    /// <summary>Ngày theo giờ Việt Nam (bao gồm cả ngày).</summary>
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Action { get; set; }
    public string? EntityType { get; set; }
    public long? EntityId { get; set; }
    /// <summary>Người thực hiện.</summary>
    public int? UserId { get; set; }
}

/// <summary>FR01-10 Nhật ký hoạt động. Chỉ đọc; không có API sửa/xóa nhật ký (NFR-S11).</summary>
[ApiController]
[Route("api/admin/audit-logs")]
[Authorize(Roles = RoleCodes.Admin)]
public class AuditLogsController(AppDbContext db) : ControllerBase
{
    private static readonly TimeSpan VnOffset = TimeSpan.FromHours(7);

    [HttpGet]
    public async Task<PagedResult<AuditLogItem>> List([FromQuery] AuditLogQuery f, CancellationToken ct)
    {
        var query = db.AuditLogs.AsNoTracking();
        if (f.From is { } from) { var fromUtc = from.ToDateTime(TimeOnly.MinValue) - VnOffset; query = query.Where(a => a.CreatedAt >= fromUtc); }
        if (f.To is { } to) { var t = to.AddDays(1).ToDateTime(TimeOnly.MinValue) - VnOffset; query = query.Where(a => a.CreatedAt < t); }
        if (!string.IsNullOrWhiteSpace(f.Action)) query = query.Where(a => a.Action == f.Action);
        if (!string.IsNullOrWhiteSpace(f.EntityType)) query = query.Where(a => a.EntityType == f.EntityType);
        if (f.EntityId is { } eid) query = query.Where(a => a.EntityId == eid);
        if (f.UserId is { } uid) query = query.Where(a => a.UserId == uid);

        var rows = from a in query
                   join u in db.Users on a.UserId equals u.UserId into gj
                   from u in gj.DefaultIfEmpty()
                   orderby a.AuditLogId descending
                   select new AuditLogItem(a.AuditLogId, a.CreatedAt, a.UserId, u.Username, u.FullName,
                       a.Action, a.EntityType, a.EntityId, a.Note, a.DataJson, a.IpAddress);
        return await rows.ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);
    }

    /// <summary>Danh sách mã thao tác và loại đối tượng đã có, cho ô lọc.</summary>
    [HttpGet("facets")]
    public async Task<AuditFacets> Facets(CancellationToken ct) => new(
        await db.AuditLogs.Select(a => a.Action).Distinct().OrderBy(x => x).ToArrayAsync(ct),
        await db.AuditLogs.Select(a => a.EntityType).Distinct().OrderBy(x => x).ToArrayAsync(ct));
}

public record AuditFacets(string[] Actions, string[] EntityTypes);
