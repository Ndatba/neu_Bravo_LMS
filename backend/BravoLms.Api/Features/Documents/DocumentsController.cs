using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Documents;

/// <summary>Bộ lọc kho/quản lý tài liệu. Tham số [FromQuery] đặt tên <c>f</c> (xem lưu ý kỹ thuật trong CLAUDE.md).</summary>
public record DocumentFilter(string? Q = null, int? CategoryId = null, string? Status = null, bool PendingReview = false,
    string? Visibility = null, string? Format = null, string? OpenStatus = null, int Page = 1, int PageSize = 20);

public record DocumentListItem(int DocumentId, string Title, string? Description, string? Keywords, int CategoryId,
    string CategoryName, string Visibility, string Status, int? CurrentVersionNo, string? FileName, string? MimeType,
    long? FileSizeBytes, DateTime? CurrentUploadedAt, string? OwnerName, int? OpenVersionNo, string? OpenVersionStatus)
{
    /// <summary>Tệp của phiên bản đang soạn/chờ duyệt (chỉ ở danh sách quản lý).</summary>
    public string? OpenFileName { get; init; }
    /// <summary>Người tải phiên bản hiện hành (khác người tạo tài liệu khi bản mới do người khác tải).</summary>
    public string? CurrentUploaderName { get; init; }
    /// <summary>Lần gửi duyệt gần nhất của bản đang chờ (AuditLogs <c>DOC_SUBMIT</c>).</summary>
    public DateTime? SubmittedAt { get; init; }
    public string? SubmittedByName { get; init; }
    /// <summary>Lần công bố hoặc duyệt bản hiện hành gần nhất (AuditLogs); null = chưa từng công bố.</summary>
    public DateTime? PublishedAt { get; init; }
    /// <summary>Phòng ban và mã vai trò được xem khi phạm vi là giới hạn.</summary>
    public string[] AccessDepartments { get; init; } = [];
    public string[] AccessRoles { get; init; } = [];
}

public record AccessEntry(int? DepartmentId, string? DepartmentName, string? RoleCode);

public record DocumentVersionDto(int DocumentVersionId, int VersionNo, string FileName, string MimeType, long FileSizeBytes,
    string? ChangeNote, string Status, string? ReviewNote, string? UploaderName, DateTime UploadedAt, bool IsCurrent,
    int UsageCount);

public record DocumentDetail(int DocumentId, string Title, string? Description, string? Keywords, int CategoryId,
    string CategoryName, string Visibility, string Status, int? CurrentVersionId, string? OwnerName, DateTime CreatedAt,
    bool CanManage, bool CanReview, bool CanEditAccess, List<AccessEntry> Access, List<DocumentVersionDto> Versions);

/// <summary>Đăng tài liệu mới (multipart): thông tin + phạm vi đề xuất + tệp phiên bản 1.</summary>
public class CreateDocumentForm
{
    [Required, MaxLength(300)] public string Title { get; set; } = "";
    public string? Description { get; set; }
    [MaxLength(500)] public string? Keywords { get; set; }
    [Required] public int CategoryId { get; set; }
    [Required] public string Visibility { get; set; } = Domain.Visibility.All_;
    public List<int> DepartmentIds { get; set; } = [];
    public List<string> RoleCodes { get; set; } = [];
    [MaxLength(1000)] public string? ChangeNote { get; set; }
    [Required] public IFormFile? File { get; set; }
}

/// <summary>Tải tệp phiên bản mới (hoặc thay tệp của phiên bản đang Nháp/Yêu cầu sửa).</summary>
public class DocumentVersionForm
{
    [MaxLength(1000)] public string? ChangeNote { get; set; }
    [Required] public IFormFile? File { get; set; }
}

public record UpdateDocumentRequest([Required, MaxLength(300)] string Title, string? Description,
    [MaxLength(500)] string? Keywords, int CategoryId);

public record SetDocumentAccessRequest([Required] string Visibility, List<int> DepartmentIds, List<string> RoleCodes);

public record DocumentDecisionRequest([MaxLength(1000)] string? Note);

public record UnpublishDocumentRequest([Required, MaxLength(1000)] string Reason);

public record DocumentHistoryItem(DateTime At, string Action, string? UserName, string? Note);

/// <summary>
/// Kho tài liệu dùng chung (FR02-11 → FR02-15). Vòng đời:
/// tài liệu Nháp → Chờ duyệt → Đã công bố ⇄ Ngừng công bố; mỗi lần cập nhật là một phiên bản mới
/// (Nháp → Chờ duyệt → Đã duyệt / Yêu cầu sửa). Phiên bản đã duyệt bất biến; duyệt bản mới chỉ đổi
/// <c>CurrentVersionId</c>, hoạt động khóa đào tạo đã gắn bản cũ giữ nguyên (BR-10, AT-11).
/// Người quản lý: QLĐT mọi tài liệu, GV tài liệu mình tạo. Công bố/ngừng công bố: chỉ QLĐT.
/// Lịch sử gửi duyệt/duyệt ghi AuditLogs (EntityType = Document).
/// </summary>
[ApiController]
[Route("api/documents")]
[Authorize]
public class DocumentsController(AppDbContext db, DocumentPolicy policy, DocumentSearch search, FileStorage storage,
    AuditService audit, Notifier notifier) : ControllerBase
{
    private const string Entity = "Document";
    private const string Managers = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}";

    // ───────── Kho tài liệu (FR02-14) ─────────

    /// <summary>Kho: tài liệu Đã công bố mà người dùng được xem; tìm theo tiêu đề/từ khóa/mô tả, lọc danh mục (gồm danh mục con).</summary>
    [HttpGet]
    public async Task<PagedResult<DocumentListItem>> Library([FromQuery] DocumentFilter f, CancellationToken ct)
    {
        var v = await policy.ViewerAsync(ct);
        var q = await FilterAsync(policy.Visible(db.Documents.AsNoTracking(), v), f, ct);
        return await Project(q.OrderBy(d => d.Title), includeOpen: false).ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);
    }

    /// <summary>Quản lý: QLĐT mọi tài liệu, GV tài liệu mình tạo; lọc trạng thái hoặc "có phiên bản chờ duyệt".</summary>
    [HttpGet("manage")]
    [Authorize(Roles = Managers)]
    public async Task<PagedResult<DocumentListItem>> Manage([FromQuery] DocumentFilter f, CancellationToken ct)
    {
        var v = await policy.ViewerAsync(ct);
        var q = policy.Managed(db.Documents.AsNoTracking(), v);
        if (!string.IsNullOrEmpty(f.Status)) q = q.Where(d => d.Status == f.Status);
        if (f.PendingReview)
            q = q.Where(d => db.DocumentVersions.Any(x => x.DocumentId == d.DocumentId && x.Status == DocumentVersionStatus.Pending));
        if (!string.IsNullOrEmpty(f.Visibility)) q = q.Where(d => d.Visibility == f.Visibility);
        if (f.OpenStatus == "NONE")
            q = q.Where(d => !db.DocumentVersions.Any(x => x.DocumentId == d.DocumentId && DocumentRules.OpenVersion.Contains(x.Status)));
        else if (!string.IsNullOrEmpty(f.OpenStatus))
            q = q.Where(d => db.DocumentVersions.Any(x => x.DocumentId == d.DocumentId && x.Status == f.OpenStatus));
        q = await FilterAsync(q, f, ct);
        // Hàng chờ duyệt: bản chờ lâu nhất lên đầu; danh sách quản lý: mới cập nhật lên đầu
        var sorted = f.PendingReview
            ? q.OrderBy(d => db.AuditLogs.Where(l => l.EntityType == Entity && l.EntityId == d.DocumentId && l.Action == "DOC_SUBMIT")
                .Max(l => (DateTime?)l.CreatedAt)).ThenBy(d => d.DocumentId)
            : q.OrderByDescending(d => d.UpdatedAt ?? d.CreatedAt).ThenByDescending(d => d.DocumentId);
        var page = await Project(sorted, includeOpen: true).ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);
        return new PagedResult<DocumentListItem>(await EnrichAsync(page.Items, ct), page.Total, page.Page, page.PageSize);
    }

    /// <summary>Bổ sung mốc gửi duyệt/công bố (từ AuditLogs) và phạm vi truy cập cho một trang danh sách quản lý.</summary>
    private async Task<List<DocumentListItem>> EnrichAsync(IReadOnlyList<DocumentListItem> items, CancellationToken ct)
    {
        var ids = items.Select(i => i.DocumentId).ToArray();
        var entityIds = ids.Select(i => (long)i).ToArray();
        string[] actions = ["DOC_SUBMIT", "DOC_PUBLISH", "DOC_APPROVE"];
        var logs = await db.AuditLogs
            .Where(l => l.EntityType == Entity && l.EntityId != null && entityIds.Contains(l.EntityId.Value) && actions.Contains(l.Action))
            .OrderBy(l => l.AuditLogId)
            .Select(l => new
            {
                Id = l.EntityId!.Value, Act = l.Action, l.CreatedAt,
                Name = db.Users.Where(u => u.UserId == l.UserId).Select(u => u.FullName).FirstOrDefault(),
            }).ToListAsync(ct);
        var access = await db.DocumentAccess.Where(a => ids.Contains(a.DocumentId))
            .Select(a => new
            {
                a.DocumentId, a.RoleCode,
                Dept = db.Departments.Where(x => x.DepartmentId == a.DepartmentId).Select(x => x.Name).FirstOrDefault(),
            }).ToListAsync(ct);
        return items.Select(i =>
        {
            var submit = i.OpenVersionStatus == DocumentVersionStatus.Pending
                ? logs.LastOrDefault(l => l.Id == i.DocumentId && l.Act == "DOC_SUBMIT") : null;
            var publish = i.CurrentVersionNo is null ? null : logs.LastOrDefault(l => l.Id == i.DocumentId && l.Act != "DOC_SUBMIT");
            return i with
            {
                SubmittedAt = submit?.CreatedAt, SubmittedByName = submit?.Name, PublishedAt = publish?.CreatedAt,
                AccessDepartments = access.Where(a => a.DocumentId == i.DocumentId && a.Dept != null).Select(a => a.Dept!).Order().ToArray(),
                AccessRoles = access.Where(a => a.DocumentId == i.DocumentId && a.RoleCode != null).Select(a => a.RoleCode!).Order().ToArray(),
            };
        }).ToList();
    }

    /// <summary>Chi tiết. Người xem thường chỉ thấy phiên bản hiện hành; người quản lý thấy mọi phiên bản và phạm vi truy cập.</summary>
    [HttpGet("{id:int}")]
    public async Task<DocumentDetail> Get(int id, CancellationToken ct)
    {
        var (d, canManage) = await policy.LoadForViewAsync(id, ct);
        return await DetailAsync(d, canManage, ct);
    }

    /// <summary>
    /// Xem trước (PDF hiển thị trực tiếp) hoặc tải tệp (FR02-15). Kiểm tra quyền ở mọi yêu cầu, kể cả đường dẫn trực tiếp (AT-12).
    /// Người xem thường chỉ tải được phiên bản hiện hành.
    /// </summary>
    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> Download(int id, [FromQuery] int? versionId, [FromQuery] bool download = false,
        CancellationToken ct = default)
    {
        var (d, canManage) = await policy.LoadForViewAsync(id, ct);
        var vid = versionId ?? d.CurrentVersionId;
        if (vid is null && canManage)
            vid = await db.DocumentVersions.Where(x => x.DocumentId == id).OrderByDescending(x => x.VersionNo)
                .Select(x => (int?)x.DocumentVersionId).FirstOrDefaultAsync(ct);
        var dv = await db.DocumentVersions.AsNoTracking().SingleOrDefaultAsync(x => x.DocumentVersionId == vid && x.DocumentId == id, ct)
                 ?? throw new BusinessException("Không tìm thấy phiên bản tài liệu.", StatusCodes.Status404NotFound);
        if (!canManage && dv.DocumentVersionId != d.CurrentVersionId) throw ScopeService.Forbidden();
        if (!storage.Exists(dv.FilePath))
            throw new BusinessException("Tệp tài liệu không còn trên máy chủ.", StatusCodes.Status404NotFound);

        var result = PhysicalFile(storage.Resolve(dv.FilePath), dv.MimeType, enableRangeProcessing: true);
        if (download || !dv.FilePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) result.FileDownloadName = dv.FileName;
        return result;
    }

    // ───────── Đăng và cập nhật (FR02-11, FR02-13) ─────────

    [HttpPost]
    [Authorize(Roles = Managers)]
    [DisableRequestSizeLimit]
    [RequestFormLimits(MultipartBodyLengthLimit = long.MaxValue)]
    public async Task<DocumentDetail> Create([FromForm] CreateDocumentForm form, CancellationToken ct)
    {
        storage.Validate(form.File, DocumentRules.Extensions);
        await EnsureCategoryAsync(form.CategoryId, ct);
        var (deptIds, roles) = await ValidateAccessAsync(form.Visibility, form.DepartmentIds, form.RoleCodes, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var d = new Document
        {
            Title = form.Title.Trim(), Description = Clean(form.Description), Keywords = Keywords(form.Keywords),
            CategoryId = form.CategoryId, Visibility = form.Visibility, Status = DocumentStatus.Draft,
        };
        db.Documents.Add(d);
        await db.SaveChangesAsync(ct);
        AddAccess(d.DocumentId, deptIds, roles);
        var v1 = await AddVersionAsync(d, 1, form.File!, form.ChangeNote, ct);
        audit.Log("DOC_CREATE", Entity, d.DocumentId, note: $"{d.Title} – bản 1: {v1.FileName}",
            data: new { d.CategoryId, d.Visibility, DepartmentIds = deptIds, RoleCodes = roles });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await DetailAsync(d, canManage: true, ct);
    }

    /// <summary>Sửa thông tin mô tả (không thuộc phiên bản nên sửa được ở mọi trạng thái).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Managers)]
    public async Task<DocumentDetail> Update(int id, UpdateDocumentRequest req, CancellationToken ct)
    {
        var d = await policy.LoadForManageAsync(id, ct);
        if (req.CategoryId != d.CategoryId) await EnsureCategoryAsync(req.CategoryId, ct);
        var before = new { d.Title, d.Description, d.Keywords, d.CategoryId };
        d.Title = req.Title.Trim();
        d.Description = Clean(req.Description);
        d.Keywords = Keywords(req.Keywords);
        d.CategoryId = req.CategoryId;
        audit.Log("DOC_UPDATE", Entity, id, data: new { before, after = new { d.Title, d.Description, d.Keywords, d.CategoryId } });
        await db.SaveChangesAsync(ct);
        return await DetailAsync(d, canManage: true, ct);
    }

    /// <summary>
    /// Phạm vi truy cập (FR02-13): QLĐT đổi được bất cứ lúc nào; GV người tạo chỉ đề xuất khi tài liệu còn Nháp.
    /// </summary>
    [HttpPut("{id:int}/access")]
    [Authorize(Roles = Managers)]
    public async Task<DocumentDetail> SetAccess(int id, SetDocumentAccessRequest req, CancellationToken ct)
    {
        var d = await policy.LoadForManageAsync(id, ct);
        var v = await policy.ViewerAsync(ct);
        if (!v.IsTrainingManager && d.Status != DocumentStatus.Draft)
            throw new BusinessException("Tài liệu đã gửi duyệt hoặc đã công bố; chỉ Quản lý đào tạo được đổi phạm vi truy cập.",
                StatusCodes.Status403Forbidden, "FORBIDDEN");
        var (deptIds, roles) = await ValidateAccessAsync(req.Visibility, req.DepartmentIds, req.RoleCodes, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.DocumentAccess.RemoveRange(await db.DocumentAccess.Where(a => a.DocumentId == id).ToListAsync(ct));
        await db.SaveChangesAsync(ct); // xóa trước để không vướng unique có lọc khi thêm lại cùng phòng ban/vai trò
        d.Visibility = req.Visibility;
        AddAccess(id, deptIds, roles);
        audit.Log("DOC_ACCESS", Entity, id, data: new { d.Visibility, DepartmentIds = deptIds, RoleCodes = roles });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await DetailAsync(d, canManage: true, ct);
    }

    /// <summary>
    /// Tải tệp mới (FR02-11). Nếu đang có phiên bản Nháp/Yêu cầu sửa thì thay tệp của phiên bản đó (chưa khóa đào tạo nào
    /// gắn được vì chưa duyệt); nếu không thì tạo phiên bản mới. Phiên bản đang chờ duyệt thì không cho tải.
    /// </summary>
    [HttpPost("{id:int}/versions")]
    [Authorize(Roles = Managers)]
    [DisableRequestSizeLimit]
    [RequestFormLimits(MultipartBodyLengthLimit = long.MaxValue)]
    public async Task<DocumentDetail> UploadVersion(int id, [FromForm] DocumentVersionForm form, CancellationToken ct)
    {
        var d = await policy.LoadForManageAsync(id, ct);
        storage.Validate(form.File, DocumentRules.Extensions);
        var open = await OpenVersionAsync(id, ct);
        if (open?.Status == DocumentVersionStatus.Pending)
            throw new BusinessException($"Bản {open.VersionNo} đang chờ duyệt; chờ Quản lý đào tạo xử lý trước khi tải tệp mới.",
                StatusCodes.Status409Conflict);

        if (open is not null)
        {
            var oldPath = open.FilePath;
            var stored = await storage.SaveAsync(form.File!, $"documents/{id}", DocumentRules.Extensions, ct);
            open.FilePath = stored.RelativePath;
            open.FileName = stored.FileName;
            open.MimeType = FileStorage.ContentType(stored.RelativePath);
            open.FileSizeBytes = stored.SizeBytes;
            open.UploadedBy = (await policy.ViewerAsync(ct)).UserId;
            open.UploadedAt = DateTime.UtcNow;
            open.Status = DocumentVersionStatus.Draft; // phản hồi (ReviewNote) giữ lại tới khi gửi duyệt lại
            if (!string.IsNullOrWhiteSpace(form.ChangeNote)) open.ChangeNote = form.ChangeNote.Trim();
            audit.Log("DOC_VERSION_REPLACE", Entity, id, note: $"Bản {open.VersionNo}: {stored.FileName}");
            await db.SaveChangesAsync(ct);
            storage.Delete(oldPath); // tệp cũ của phiên bản chưa duyệt không còn được tham chiếu
        }
        else
        {
            var no = (await db.DocumentVersions.Where(x => x.DocumentId == id).MaxAsync(x => (int?)x.VersionNo, ct) ?? 0) + 1;
            var v = await AddVersionAsync(d, no, form.File!, form.ChangeNote, ct);
            audit.Log("DOC_VERSION_UPLOAD", Entity, id, note: $"Bản {no}: {v.FileName}");
            await db.SaveChangesAsync(ct);
        }
        return await DetailAsync(d, canManage: true, ct);
    }

    // ───────── Kiểm duyệt và công bố (FR02-12) ─────────

    /// <summary>Gửi duyệt phiên bản đang soạn; báo mọi QLĐT.</summary>
    [HttpPost("{id:int}/submit")]
    [Authorize(Roles = Managers)]
    public async Task<DocumentDetail> Submit(int id, CancellationToken ct)
    {
        var d = await policy.LoadForManageAsync(id, ct);
        var open = await OpenVersionAsync(id, ct);
        if (open is null)
            throw new BusinessException("Không có phiên bản mới để gửi duyệt; hãy tải tệp lên trước.", StatusCodes.Status409Conflict);
        if (open.Status == DocumentVersionStatus.Pending)
            throw new BusinessException($"Bản {open.VersionNo} đã gửi duyệt.", StatusCodes.Status409Conflict);

        open.Status = DocumentVersionStatus.Pending;
        open.ReviewNote = null; // phản hồi lần trước vẫn tra được trong lịch sử
        d.Status = DocumentRules.StatusAfterSubmit(d.Status);
        audit.Log("DOC_SUBMIT", Entity, id, note: $"Bản {open.VersionNo}");
        notifier.Send(await notifier.TrainingManagersAsync(ct), NotificationTypes.Review,
            $"Tài liệu \"{d.Title}\" (bản {open.VersionNo}) đang chờ duyệt", open.ChangeNote, NotificationRefs.Document, id);
        await db.SaveChangesAsync(ct);
        return await DetailAsync(d, canManage: true, ct);
    }

    /// <summary>QLĐT yêu cầu chỉnh sửa: bắt buộc phản hồi; phiên bản → Yêu cầu sửa; báo người tạo.</summary>
    [HttpPost("{id:int}/return")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<DocumentDetail> Return(int id, DocumentDecisionRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Note)) throw new BusinessException("Nhập nội dung cần chỉnh sửa để gửi người đăng.");
        var d = await policy.LoadForManageAsync(id, ct);
        var v = await PendingVersionAsync(id, ct);
        v.Status = DocumentVersionStatus.Rejected;
        v.ReviewNote = req.Note.Trim();
        d.Status = DocumentRules.StatusAfterReturn(d.Status);
        audit.Log("DOC_RETURN", Entity, id, note: $"Bản {v.VersionNo}: {v.ReviewNote}");
        NotifyOwner(d, NotificationTypes.Review, $"Tài liệu \"{d.Title}\" (bản {v.VersionNo}) cần chỉnh sửa", v.ReviewNote);
        await db.SaveChangesAsync(ct);
        return await DetailAsync(d, canManage: true, ct);
    }

    /// <summary>
    /// QLĐT duyệt: phiên bản → Đã duyệt và trở thành phiên bản hiện hành; tài liệu lần đầu được duyệt thì công bố.
    /// Phiên bản đã duyệt trước đó vẫn giữ nguyên cho các hoạt động đang tham chiếu.
    /// </summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<DocumentDetail> Approve(int id, DocumentDecisionRequest req, CancellationToken ct)
    {
        var d = await policy.LoadForManageAsync(id, ct);
        var v = await PendingVersionAsync(id, ct);
        return await ApproveAsync(d, v, req.Note, null, ct);
    }

    /// <summary>QLĐT đăng ngay phiên bản Nháp hoặc Cần chỉnh sửa, không phải tự gửi rồi tự duyệt. Nhật ký ghi rõ là đăng ngay.</summary>
    [HttpPost("{id:int}/publish-now")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<DocumentDetail> PublishNow(int id, CancellationToken ct)
    {
        var d = await policy.LoadForManageAsync(id, ct);
        var v = await OpenVersionAsync(id, ct)
                ?? throw new BusinessException("Không có phiên bản mới để đăng; hãy tải tệp lên trước.", StatusCodes.Status409Conflict);
        if (v.Status == DocumentVersionStatus.Pending)
            throw new BusinessException($"Bản {v.VersionNo} đang chờ duyệt; hãy duyệt hoặc trả về.", StatusCodes.Status409Conflict);
        return await ApproveAsync(d, v, null, "đăng ngay, không qua gửi duyệt", ct);
    }

    private async Task<DocumentDetail> ApproveAsync(Document d, DocumentVersion v, string? note, string? auditNote, CancellationToken ct)
    {
        var id = d.DocumentId;
        await EnsureAccessCompleteAsync(d, ct);

        var before = d.Status;
        v.Status = DocumentVersionStatus.Approved;
        v.ReviewNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        d.CurrentVersionId = v.DocumentVersionId;
        d.Status = DocumentRules.StatusAfterApprove(before);
        audit.Log("DOC_APPROVE", Entity, id, note: $"Bản {v.VersionNo}" + ((auditNote ?? v.ReviewNote) is { } n ? $": {n}" : ""));
        if (before != DocumentStatus.Published && d.Status == DocumentStatus.Published)
            audit.Log("DOC_PUBLISH", Entity, id, note: $"Bản {v.VersionNo}");
        NotifyOwner(d, NotificationTypes.Publish,
            $"Tài liệu \"{d.Title}\" (bản {v.VersionNo}) đã được duyệt" + (d.Status == DocumentStatus.Published ? " và công bố" : ""),
            v.ReviewNote);
        await db.SaveChangesAsync(ct);
        return await DetailAsync(d, canManage: true, ct);
    }

    /// <summary>
    /// Ngừng công bố (FR02-12): tài liệu không còn trong kho; hoạt động khóa đào tạo đã gắn vẫn mở được cho người đang học (BR-11).
    /// </summary>
    [HttpPost("{id:int}/unpublish")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<DocumentDetail> Unpublish(int id, UnpublishDocumentRequest req, CancellationToken ct)
    {
        var d = await policy.LoadForManageAsync(id, ct);
        if (d.Status != DocumentStatus.Published)
            throw new BusinessException("Chỉ ngừng công bố được tài liệu đang công bố.", StatusCodes.Status409Conflict);
        d.Status = DocumentStatus.Unpublished;
        audit.Log("DOC_UNPUBLISH", Entity, id, note: req.Reason.Trim());
        NotifyOwner(d, NotificationTypes.Publish, $"Tài liệu \"{d.Title}\" đã ngừng công bố", req.Reason.Trim());
        await db.SaveChangesAsync(ct);
        return await DetailAsync(d, canManage: true, ct);
    }

    [HttpPost("{id:int}/republish")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<DocumentDetail> Republish(int id, CancellationToken ct)
    {
        var d = await policy.LoadForManageAsync(id, ct);
        if (d.Status != DocumentStatus.Unpublished || d.CurrentVersionId is null)
            throw new BusinessException("Chỉ công bố lại được tài liệu đã ngừng công bố.", StatusCodes.Status409Conflict);
        await EnsureAccessCompleteAsync(d, ct);
        d.Status = DocumentStatus.Published;
        audit.Log("DOC_PUBLISH", Entity, id, note: "Công bố lại");
        await db.SaveChangesAsync(ct);
        return await DetailAsync(d, canManage: true, ct);
    }

    /// <summary>Lịch sử đăng, gửi duyệt, duyệt, công bố (từ AuditLogs).</summary>
    [HttpGet("{id:int}/history")]
    [Authorize(Roles = Managers)]
    public async Task<List<DocumentHistoryItem>> History(int id, CancellationToken ct)
    {
        await policy.LoadForManageAsync(id, ct);
        return await (from l in db.AuditLogs
                      where l.EntityType == Entity && l.EntityId == id
                      orderby l.AuditLogId descending
                      select new DocumentHistoryItem(l.CreatedAt, l.Action,
                          db.Users.Where(u => u.UserId == l.UserId).Select(u => u.FullName).FirstOrDefault(), l.Note))
            .Take(200).ToListAsync(ct);
    }

    // ───────── hỗ trợ ─────────

    private async Task<IQueryable<Document>> FilterAsync(IQueryable<Document> q, DocumentFilter f, CancellationToken ct)
    {
        if (f.CategoryId is { } cid)
        {
            var all = await db.Categories.AsNoTracking().Where(c => c.CategoryType == CategoryTypes.Document)
                .Select(c => new { c.CategoryId, c.ParentId }).ToListAsync(ct);
            var ids = new HashSet<int> { cid };
            for (var added = true; added;)
            {
                added = false;
                foreach (var c in all)
                    if (c.ParentId is { } p && ids.Contains(p) && ids.Add(c.CategoryId)) added = true;
            }
            var list = ids.ToList();
            q = q.Where(d => list.Contains(d.CategoryId));
        }
        // Định dạng theo tệp của phiên bản hiện hành; tài liệu chưa công bố xét tệp mới nhất
        if (!string.IsNullOrEmpty(f.Format))
        {
            var ext = "." + f.Format.Trim().TrimStart('.').ToLowerInvariant();
            q = q.Where(d => db.DocumentVersions.Where(x => x.DocumentId == d.DocumentId)
                .OrderByDescending(x => x.DocumentVersionId == d.CurrentVersionId).ThenByDescending(x => x.VersionNo)
                .Select(x => x.FileName).First().EndsWith(ext));
        }
        return await search.ApplyAsync(q, f.Q, ct);
    }

    private IQueryable<DocumentListItem> Project(IQueryable<Document> q, bool includeOpen) =>
        from d in q
        let cur = db.DocumentVersions.FirstOrDefault(x => x.DocumentVersionId == d.CurrentVersionId)
        let open = db.DocumentVersions.Where(x => includeOpen && x.DocumentId == d.DocumentId
                                                  && DocumentRules.OpenVersion.Contains(x.Status))
            .OrderByDescending(x => x.VersionNo).FirstOrDefault()
        select new DocumentListItem(d.DocumentId, d.Title, d.Description, d.Keywords, d.CategoryId,
            db.Categories.Where(c => c.CategoryId == d.CategoryId).Select(c => c.Name).First(),
            d.Visibility, d.Status,
            cur == null ? null : cur.VersionNo, cur == null ? null : cur.FileName, cur == null ? null : cur.MimeType,
            cur == null ? null : cur.FileSizeBytes, cur == null ? null : cur.UploadedAt,
            db.Users.Where(u => u.UserId == d.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
            open == null ? null : open.VersionNo, open == null ? null : open.Status)
        {
            OpenFileName = open == null ? null : open.FileName,
            CurrentUploaderName = !includeOpen || cur == null ? null
                : db.Users.Where(u => u.UserId == cur.UploadedBy).Select(u => u.FullName).FirstOrDefault(),
        };

    private async Task<DocumentDetail> DetailAsync(Document d, bool canManage, CancellationToken ct)
    {
        var viewer = await policy.ViewerAsync(ct);
        var category = await db.Categories.Where(c => c.CategoryId == d.CategoryId).Select(c => c.Name).SingleAsync(ct);
        var owner = await db.Users.Where(u => u.UserId == d.CreatedBy).Select(u => u.FullName).FirstOrDefaultAsync(ct);
        var currentId = d.CurrentVersionId;

        var versionsQuery = db.DocumentVersions.AsNoTracking().Where(x => x.DocumentId == d.DocumentId);
        if (!canManage) versionsQuery = versionsQuery.Where(x => x.DocumentVersionId == currentId);
        var versions = await versionsQuery.OrderByDescending(x => x.VersionNo)
            .Select(x => new DocumentVersionDto(x.DocumentVersionId, x.VersionNo, x.FileName, x.MimeType, x.FileSizeBytes,
                x.ChangeNote, x.Status, canManage ? x.ReviewNote : null,
                db.Users.Where(u => u.UserId == x.UploadedBy).Select(u => u.FullName).FirstOrDefault(),
                x.UploadedAt, x.DocumentVersionId == currentId,
                db.LearningActivities.Count(a => a.DocumentVersionId == x.DocumentVersionId)))
            .ToListAsync(ct);

        var access = canManage
            ? await db.DocumentAccess.AsNoTracking().Where(a => a.DocumentId == d.DocumentId)
                .OrderBy(a => a.RoleCode).ThenBy(a => a.DepartmentId)
                .Select(a => new AccessEntry(a.DepartmentId,
                    db.Departments.Where(x => x.DepartmentId == a.DepartmentId).Select(x => x.Name).FirstOrDefault(), a.RoleCode))
                .ToListAsync(ct)
            : [];

        return new DocumentDetail(d.DocumentId, d.Title, d.Description, d.Keywords, d.CategoryId, category, d.Visibility,
            d.Status, d.CurrentVersionId, owner, d.CreatedAt, canManage, viewer.IsTrainingManager,
            canManage && (viewer.IsTrainingManager || d.Status == DocumentStatus.Draft), access, versions);
    }

    private async Task<DocumentVersion> AddVersionAsync(Document d, int versionNo, IFormFile file, string? changeNote,
        CancellationToken ct)
    {
        var stored = await storage.SaveAsync(file, $"documents/{d.DocumentId}", DocumentRules.Extensions, ct);
        var v = new DocumentVersion
        {
            DocumentId = d.DocumentId, VersionNo = versionNo, FilePath = stored.RelativePath, FileName = stored.FileName,
            MimeType = FileStorage.ContentType(stored.RelativePath), FileSizeBytes = stored.SizeBytes,
            ChangeNote = Clean(changeNote), Status = DocumentVersionStatus.Draft,
            UploadedBy = (await policy.ViewerAsync(ct)).UserId, UploadedAt = DateTime.UtcNow,
        };
        db.DocumentVersions.Add(v);
        await db.SaveChangesAsync(ct);
        return v;
    }

    /// <summary>Phiên bản đang mở (Nháp/Chờ duyệt/Yêu cầu sửa) — tối đa một.</summary>
    private Task<DocumentVersion?> OpenVersionAsync(int documentId, CancellationToken ct) =>
        db.DocumentVersions.Where(x => x.DocumentId == documentId && DocumentRules.OpenVersion.Contains(x.Status))
            .OrderByDescending(x => x.VersionNo).FirstOrDefaultAsync(ct);

    private async Task<DocumentVersion> PendingVersionAsync(int documentId, CancellationToken ct) =>
        await db.DocumentVersions.Where(x => x.DocumentId == documentId && x.Status == DocumentVersionStatus.Pending)
            .SingleOrDefaultAsync(ct)
        ?? throw new BusinessException("Tài liệu không có phiên bản chờ duyệt.", StatusCodes.Status409Conflict);

    private async Task EnsureCategoryAsync(int categoryId, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.CategoryId == categoryId && c.CategoryType == CategoryTypes.Document && c.IsActive, ct))
            throw new BusinessException("Danh mục tài liệu không hợp lệ hoặc đã ngừng sử dụng.");
    }

    private async Task<(List<int> DepartmentIds, List<string> RoleCodes)> ValidateAccessAsync(string visibility,
        List<int>? departmentIds, List<string>? roleCodes, CancellationToken ct)
    {
        var depts = visibility == Visibility.All_ ? [] : (departmentIds ?? []).Distinct().ToList();
        var roles = visibility == Visibility.All_ ? [] : (roleCodes ?? []).Distinct().ToList();
        var error = DocumentRules.ValidateAccess(visibility, depts, roles);
        if (error is not null) throw new BusinessException(error);
        if (depts.Count > 0 && await db.Departments.CountAsync(x => depts.Contains(x.DepartmentId), ct) != depts.Count)
            throw new BusinessException("Phòng ban được chọn không tồn tại.");
        return (depts, roles);
    }

    private void AddAccess(int documentId, List<int> departmentIds, List<string> roleCodes)
    {
        db.DocumentAccess.AddRange(departmentIds.Select(x => new DocumentAccess { DocumentId = documentId, DepartmentId = x }));
        db.DocumentAccess.AddRange(roleCodes.Select(r => new DocumentAccess { DocumentId = documentId, RoleCode = r }));
    }

    /// <summary>Tài liệu giới hạn phải có ít nhất một phòng ban/vai trò trước khi công bố.</summary>
    private async Task EnsureAccessCompleteAsync(Document d, CancellationToken ct)
    {
        if (d.Visibility == Visibility.Restricted && !await db.DocumentAccess.AnyAsync(a => a.DocumentId == d.DocumentId, ct))
            throw new BusinessException("Tài liệu giới hạn chưa có phòng ban hoặc vai trò nào được xem.");
    }

    private void NotifyOwner(Document d, string type, string title, string? content)
    {
        if (d.CreatedBy is { } owner) notifier.Send([owner], type, title, content, NotificationRefs.Document, d.DocumentId);
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string? Keywords(string? raw)
    {
        var k = DocumentRules.NormalizeKeywords(raw);
        if (k is { Length: > 500 }) throw new BusinessException("Từ khóa quá dài (tối đa 500 ký tự).");
        return k;
    }
}
