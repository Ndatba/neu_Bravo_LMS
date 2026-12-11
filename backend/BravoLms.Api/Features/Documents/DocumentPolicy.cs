using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Documents;

/// <summary>
/// Kiểm tra quyền tài liệu phía máy chủ (FR02-13, NFR-S04, AT-12). Quy tắc nằm ở <see cref="DocumentRules"/>;
/// <see cref="Visible"/> là cùng quy tắc viết thành biểu thức để lọc danh sách ngay trong SQL.
/// </summary>
public class DocumentPolicy(AppDbContext db, ICurrentUser me)
{
    private ViewerFacts? viewer;

    public async Task<ViewerFacts> ViewerAsync(CancellationToken ct)
    {
        if (viewer is not null) return viewer;
        var id = me.UserId ?? throw new BusinessException("Chưa đăng nhập.", StatusCodes.Status401Unauthorized);
        var dept = await db.Users.Where(u => u.UserId == id).Select(u => u.DepartmentId).SingleAsync(ct);
        return viewer = new ViewerFacts(id, dept, RoleCodes.All.Where(me.IsInRole).ToArray());
    }

    /// <summary>Tài liệu Đã công bố mà người dùng được xem — dùng cho kho tài liệu và hộp chọn học liệu.</summary>
    public IQueryable<Document> Visible(IQueryable<Document> q, ViewerFacts v)
    {
        q = q.Where(d => d.Status == DocumentStatus.Published);
        if (v.IsTrainingManager) return q;
        var roles = v.Roles.ToArray();
        var isInstructor = v.Roles.Contains(RoleCodes.Instructor);
        return q.Where(d => d.Visibility == Visibility.All_
                            || (isInstructor && d.CreatedBy == v.UserId)
                            || db.DocumentAccess.Any(a => a.DocumentId == d.DocumentId
                                                          && (a.DepartmentId == v.DepartmentId
                                                              || (a.RoleCode != null && roles.Contains(a.RoleCode)))));
    }

    /// <summary>Tài liệu người dùng quản lý được: QLĐT mọi tài liệu, GV tài liệu mình tạo.</summary>
    public IQueryable<Document> Managed(IQueryable<Document> q, ViewerFacts v) =>
        v.IsTrainingManager ? q : q.Where(d => d.CreatedBy == v.UserId);

    public async Task<DocumentFacts> FactsAsync(Document d, CancellationToken ct)
    {
        var access = await db.DocumentAccess.AsNoTracking().Where(a => a.DocumentId == d.DocumentId).ToListAsync(ct);
        return new DocumentFacts(d.Status, d.Visibility, d.CreatedBy,
            access.Where(a => a.DepartmentId != null).Select(a => a.DepartmentId!.Value).ToList(),
            access.Where(a => a.RoleCode != null).Select(a => a.RoleCode!).ToList());
    }

    /// <summary>Nạp tài liệu; không có quyền xem → 403 (không tiết lộ nội dung), không tồn tại → 404.</summary>
    public async Task<(Document Doc, bool CanManage)> LoadForViewAsync(int id, CancellationToken ct)
    {
        var d = await Find(id, ct);
        var v = await ViewerAsync(ct);
        var facts = await FactsAsync(d, ct);
        if (!DocumentRules.CanView(facts, v)) throw ScopeService.Forbidden();
        return (d, DocumentRules.CanManage(facts, v));
    }

    /// <summary>Nạp tài liệu để sửa/gửi duyệt: QLĐT hoặc GV người tạo.</summary>
    public async Task<Document> LoadForManageAsync(int id, CancellationToken ct)
    {
        var d = await Find(id, ct);
        var v = await ViewerAsync(ct);
        if (!DocumentRules.CanManage(await FactsAsync(d, ct), v)) throw ScopeService.Forbidden();
        return d;
    }

    private async Task<Document> Find(int id, CancellationToken ct) =>
        await db.Documents.SingleOrDefaultAsync(x => x.DocumentId == id, ct)
        ?? throw new BusinessException("Không tìm thấy tài liệu.", StatusCodes.Status404NotFound);
}

/// <summary>
/// Tìm kiếm tài liệu (FR02-14): dùng chỉ mục toàn văn nếu máy chủ có (Data/Sql/03_FullText.sql),
/// ngược lại dùng LIKE không phân biệt hoa thường và dấu (máy dev SQL Express không có Full-Text Search).
/// </summary>
public class DocumentSearch(IServiceScopeFactory scopes, ILogger<DocumentSearch> logger)
{
    private bool? fullText;

    public const string AccentInsensitive = "Latin1_General_100_CI_AI";

    public async Task<bool> UseFullTextAsync(CancellationToken ct)
    {
        if (fullText is { } known) return known;
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        try
        {
            var n = await db.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS [Value] FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.Documents')").SingleAsync(ct);
            fullText = n > 0;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không kiểm tra được chỉ mục toàn văn; dùng LIKE");
            fullText = false;
        }
        logger.LogInformation("Tìm kiếm tài liệu dùng {Mode}", fullText.Value ? "chỉ mục toàn văn" : "LIKE");
        return fullText.Value;
    }

    public async Task<IQueryable<Document>> ApplyAsync(IQueryable<Document> q, string? text, CancellationToken ct)
    {
        var terms = DocumentRules.SearchTerms(text);
        if (terms.Length == 0) return q;
        if (await UseFullTextAsync(ct))
        {
            foreach (var t in terms)
            {
                var term = t;
                q = q.Where(d => EF.Functions.FreeText(d.Title, term)
                                 || EF.Functions.FreeText(d.Keywords!, term)
                                 || EF.Functions.FreeText(d.Description!, term));
            }
            return q;
        }
        foreach (var t in terms)
        {
            var term = t;
            q = q.Where(d => EF.Functions.Collate(d.Title, AccentInsensitive).Contains(term)
                             || EF.Functions.Collate(d.Keywords!, AccentInsensitive).Contains(term)
                             || EF.Functions.Collate(d.Description!, AccentInsensitive).Contains(term));
        }
        return q;
    }
}
