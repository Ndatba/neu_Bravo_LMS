namespace BravoLms.Api.Domain;

/// <summary>
/// Vai trò của một người đối với một diễn đàn (khóa hoặc lớp), do lớp truy cập dữ liệu tính sẵn.
/// </summary>
/// <param name="IsManager">QLĐT — điều hành mọi diễn đàn (FR05-06), cấu hình (FR05-01, FR05-07).</param>
/// <param name="IsModerator">GV phụ trách: nội dung khóa (diễn đàn chung và mọi diễn đàn lớp của khóa) hoặc GV của lớp (diễn đàn lớp đó).</param>
/// <param name="IsParticipantInstructor">GV dạy một lớp của khóa — tham gia diễn đàn chung, không điều hành.</param>
/// <param name="HasEnrollment">Từng ghi danh vào khóa (diễn đàn chung) hoặc vào lớp (diễn đàn lớp), mọi trạng thái.</param>
/// <param name="HasActiveEnrollment">Có ghi danh đang hiệu lực (Chưa bắt đầu/Đang học).</param>
public record ForumMembership(bool IsManager, bool IsModerator, bool IsParticipantInstructor, bool HasEnrollment, bool HasActiveEnrollment);

/// <summary>Quyền đã xét của một người trên một diễn đàn. <see cref="PostBlock"/> là lý do không đăng được (null = đăng được).</summary>
public record ForumAccess(bool CanView, bool CanModerate, bool CanPost, string? PostBlock);

/// <summary>
/// Quy tắc diễn đàn (FR05-01 → FR05-07, BR-12, PL-07, giả định 7 của kế hoạch triển khai). Hàm thuần, có test đơn vị.
/// </summary>
public static class ForumRules
{
    public const int TitleMax = 250;
    public const int ContentMax = 10_000;
    public const int HideReasonMax = 500;
    /// <summary>Giới hạn riêng cho tệp đính kèm diễn đàn (loại tệp theo cấu hình chung — PL-06).</summary>
    public const long AttachmentMaxBytes = 20L * 1024 * 1024;

    public const string ReadOnlyMessage = "Diễn đàn đang ở chế độ chỉ đọc.";
    public const string ClosedMessage = "Diễn đàn đã bị tắt.";
    public const string FormerMemberMessage = "Bạn chỉ xem được diễn đàn vì lượt học đã kết thúc hoặc đã rời khóa/lớp.";

    /// <summary>
    /// Xét quyền:
    /// <list type="bullet">
    /// <item>Điều hành = QLĐT hoặc GV phụ trách; luôn xem được, kể cả khi diễn đàn đã tắt (bảo toàn lịch sử — FR05-07).</item>
    /// <item>Thành viên khác (GV tham gia, người từng ghi danh) chỉ xem khi diễn đàn đang bật; người ngoài khóa/lớp không xem (AT-12).</item>
    /// <item>Đăng bài khi diễn đàn bật, không chỉ đọc, và là người điều hành/GV tham gia/học viên đang học (PL-07).
    /// Học viên đã hoàn thành hoặc rời khóa/lớp chỉ xem (giả định 7).</item>
    /// </list>
    /// </summary>
    public static ForumAccess Evaluate(ForumMembership m, bool enabled, bool readOnly)
    {
        var moderate = m.IsManager || m.IsModerator;
        var member = moderate || m.IsParticipantInstructor || m.HasEnrollment;
        var view = moderate || (enabled && member);
        if (!view) return new ForumAccess(false, false, false, enabled ? "Bạn không thuộc khóa/lớp của diễn đàn này." : ClosedMessage);

        string? block = !enabled ? ClosedMessage
            : readOnly ? ReadOnlyMessage
            : moderate || m.IsParticipantInstructor || m.HasActiveEnrollment ? null
            : FormerMemberMessage;
        return new ForumAccess(true, moderate, block is null, block);
    }

    /// <summary>Kiểm tra tiêu đề/nội dung; trả thông điệp lỗi hoặc null. Tiêu đề chỉ bắt buộc với chủ đề (C-06).</summary>
    public static string? ValidateText(bool isTopic, string? title, string? content)
    {
        if (isTopic)
        {
            if (string.IsNullOrWhiteSpace(title)) return "Chủ đề phải có tiêu đề.";
            if (title.Trim().Length > TitleMax) return $"Tiêu đề tối đa {TitleMax} ký tự.";
        }
        if (string.IsNullOrWhiteSpace(content)) return "Nội dung không được để trống.";
        if (content.Trim().Length > ContentMax) return $"Nội dung tối đa {ContentMax:N0} ký tự.";
        return null;
    }

    /// <summary>Chuẩn hóa nội dung văn bản thuần: bỏ khoảng trắng đầu/cuối, thống nhất xuống dòng.</summary>
    public static string CleanContent(string content) => content.Replace("\r\n", "\n").Trim();

    /// <summary>
    /// Sửa bài (FR05-04): chỉ tác giả, khi còn quyền đăng; bài đã bị ẩn thì không sửa (tránh sửa để lách kiểm duyệt).
    /// </summary>
    public static string? EditBlock(bool isAuthor, ForumAccess access, bool isHidden)
    {
        if (!isAuthor) return "Bạn chỉ sửa được bài viết của mình.";
        if (isHidden) return "Bài viết đã bị ẩn, không sửa được.";
        return access.CanPost ? null : access.PostBlock;
    }

    /// <summary>Phản hồi: cần quyền đăng và chủ đề chưa bị ẩn.</summary>
    public static string? ReplyBlock(ForumAccess access, bool topicHidden) =>
        !access.CanPost ? access.PostBlock : topicHidden ? "Chủ đề đã bị ẩn, không phản hồi được." : null;

    /// <summary>
    /// Đánh dấu giải đáp (FR05-05): tác giả chủ đề (khi còn quyền đăng) hoặc người điều hành. Câu trả lời phải là phản hồi
    /// thuộc đúng chủ đề và không bị ẩn (C-06); null = bỏ đánh dấu.
    /// </summary>
    public static string? AcceptBlock(bool isTopicAuthor, ForumAccess access, int topicId, int? replyParentId, bool replyHidden, bool clearing)
    {
        if (!access.CanModerate)
        {
            if (!isTopicAuthor) return "Chỉ người tạo chủ đề hoặc người điều hành được đánh dấu câu trả lời.";
            if (!access.CanPost) return access.PostBlock;
        }
        if (clearing) return null;
        if (replyParentId != topicId) return "Câu trả lời phải là phản hồi thuộc chủ đề này.";
        if (replyHidden) return "Không chọn được phản hồi đã bị ẩn.";
        return null;
    }

    /// <summary>
    /// Người nhận thông báo khi có phản hồi (FR05-04, X-04): người tạo chủ đề, người đã phản hồi trong chủ đề và GV phụ trách;
    /// trừ người vừa đăng và người không còn xem được diễn đàn.
    /// </summary>
    public static int[] ReplyRecipients(int topicAuthor, IEnumerable<int> previousRepliers, IEnumerable<int> instructors, int actor,
        Func<int, bool>? canView = null) =>
        new[] { topicAuthor }.Concat(previousRepliers).Concat(instructors)
            .Distinct().Where(u => u != actor && (canView?.Invoke(u) ?? true)).ToArray();

    /// <summary>Thời điểm hoạt động gần nhất của chủ đề = phản hồi mới nhất, chưa có thì lúc tạo (đặc tả 3.27).</summary>
    public static DateTime LastActivity(DateTime topicCreatedAt, DateTime? lastReplyAt) =>
        lastReplyAt is { } r && r > topicCreatedAt ? r : topicCreatedAt;
}
