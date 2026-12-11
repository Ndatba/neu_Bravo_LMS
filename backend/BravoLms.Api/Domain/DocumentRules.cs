namespace BravoLms.Api.Domain;

/// <summary>Thông tin tài liệu cần để xét quyền xem (FR02-13).</summary>
public record DocumentFacts(string Status, string Visibility, int? OwnerId,
    IReadOnlyCollection<int> DepartmentIds, IReadOnlyCollection<string> RoleCodes);

/// <summary>Người xem: tài khoản, phòng ban, các vai trò đang có.</summary>
public record ViewerFacts(int UserId, int DepartmentId, IReadOnlyCollection<string> Roles)
{
    public bool IsTrainingManager => Roles.Contains(Domain.RoleCodes.TrainingManager);
}

/// <summary>
/// Quy tắc kho tài liệu (FR02-11 → FR02-16), hàm thuần để kiểm thử đơn vị.
/// Truy vấn danh sách dùng biểu thức tương đương trong <c>DocumentPolicy</c>.
/// </summary>
public static class DocumentRules
{
    /// <summary>Phiên bản còn sửa được (thay tệp): chưa gửi duyệt hoặc bị yêu cầu sửa.</summary>
    public static readonly string[] EditableVersion = { DocumentVersionStatus.Draft, DocumentVersionStatus.Rejected };

    /// <summary>Phiên bản đang mở (chưa kết thúc duyệt) — mỗi tài liệu tối đa một.</summary>
    public static readonly string[] OpenVersion =
        { DocumentVersionStatus.Draft, DocumentVersionStatus.Pending, DocumentVersionStatus.Rejected };

    /// <summary>Loại tệp tài liệu kho (trong danh sách cho phép chung PL-06). Chỉ PDF xem trước được.</summary>
    public static readonly string[] Extensions = { ".pdf", ".docx", ".xlsx", ".pptx" };

    /// <summary>
    /// Phạm vi truy cập hợp lệ: ALL thì không kèm danh sách; RESTRICTED phải có ít nhất một phòng ban hoặc vai trò
    /// (mục 3.16 đặc tả CSDL). Trả thông điệp lỗi hoặc null.
    /// </summary>
    public static string? ValidateAccess(string visibility, IReadOnlyCollection<int> departmentIds, IReadOnlyCollection<string> roleCodes)
    {
        if (!Visibility.All.Contains(visibility)) return "Phạm vi truy cập không hợp lệ.";
        if (roleCodes.Any(r => !RoleCodes.All.Contains(r))) return "Vai trò không hợp lệ.";
        if (visibility == Visibility.Restricted && departmentIds.Count == 0 && roleCodes.Count == 0)
            return "Tài liệu giới hạn phải chọn ít nhất một phòng ban hoặc vai trò được xem.";
        return null;
    }

    /// <summary>Người quản lý tài liệu: QLĐT, hoặc GV đã tải tài liệu lên (người tạo).</summary>
    public static bool CanManage(DocumentFacts d, ViewerFacts v) =>
        v.IsTrainingManager || (v.Roles.Contains(RoleCodes.Instructor) && d.OwnerId == v.UserId);

    /// <summary>
    /// Quyền xem/tải (FR02-13, NFR-S04): người quản lý xem mọi trạng thái; người khác chỉ xem tài liệu Đã công bố
    /// khi phạm vi là ALL, hoặc thuộc bất kỳ phòng ban / có bất kỳ vai trò trong danh sách (phép OR).
    /// Không tự động bao gồm phòng ban con.
    /// </summary>
    public static bool CanView(DocumentFacts d, ViewerFacts v)
    {
        if (CanManage(d, v)) return true;
        if (d.Status != DocumentStatus.Published) return false;
        return d.Visibility == Visibility.All_
               || d.DepartmentIds.Contains(v.DepartmentId)
               || d.RoleCodes.Any(r => v.Roles.Contains(r));
    }

    /// <summary>
    /// Trạng thái tài liệu sau khi duyệt một phiên bản: lần đầu (Nháp/Chờ duyệt) → Đã công bố;
    /// đang công bố giữ nguyên; đã ngừng công bố vẫn ngừng (QLĐT công bố lại riêng).
    /// </summary>
    public static string StatusAfterApprove(string current) =>
        current == DocumentStatus.Unpublished ? DocumentStatus.Unpublished : DocumentStatus.Published;

    /// <summary>Trạng thái tài liệu sau khi gửi duyệt: chỉ tài liệu chưa từng công bố chuyển Chờ duyệt.</summary>
    public static string StatusAfterSubmit(string current) =>
        current == DocumentStatus.Draft ? DocumentStatus.Pending : current;

    /// <summary>Trạng thái tài liệu sau khi bị yêu cầu sửa: tài liệu chưa từng công bố quay về Nháp.</summary>
    public static string StatusAfterReturn(string current) =>
        current == DocumentStatus.Pending ? DocumentStatus.Draft : current;

    /// <summary>Tách chuỗi tìm kiếm thành các từ; mọi từ phải xuất hiện (ở tiêu đề, từ khóa hoặc mô tả).</summary>
    public static string[] SearchTerms(string? q) =>
        string.IsNullOrWhiteSpace(q)
            ? []
            : q.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(t => t.Length > 50 ? t[..50] : t).Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToArray();

    /// <summary>Chuẩn hóa từ khóa: tách theo dấu phẩy, bỏ trống/trùng, nối lại bằng ", ".</summary>
    public static string? NormalizeKeywords(string? keywords)
    {
        if (string.IsNullOrWhiteSpace(keywords)) return null;
        var parts = keywords.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return parts.Length == 0 ? null : string.Join(", ", parts);
    }
}
