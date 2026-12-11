using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Forum;

/// <summary>Một diễn đàn: <c>Kind</c> = <c>COURSE</c> (chung khóa) hoặc <c>CLASS</c> (riêng lớp).</summary>
public record ForumBoard(string Kind, int CourseId, string CourseCode, string CourseName, string DeliveryMode,
    int? ClassId, string? ClassCode, string? ClassName, string? ClassStatus,
    bool Enabled, bool ReadOnly, bool CanModerate, bool CanPost, string? PostBlock, bool CanConfigure,
    int TopicCount, DateTime? LastActivityAt);

public record BoardQuery(string? Keyword, bool All = false);

public record BoardSettingsRequest(int CourseId, int? ClassId, bool Enabled, bool ReadOnly);

/// <summary>Bộ lọc chủ đề: <c>Filter</c> = MINE | UNANSWERED | UNRESOLVED | RESOLVED | PINNED (trống = tất cả).</summary>
public record TopicQuery(int CourseId, int? ClassId, string? Keyword, string? Filter, int Page = 1, int PageSize = 20);

public record TopicListItem(int TopicId, string Title, string Excerpt, int AuthorId, string AuthorName, string? AuthorBadge,
    DateTime CreatedAt, DateTime LastActivityAt, int ReplyCount, bool IsPinned, bool IsHidden, bool IsResolved,
    bool HasAttachment, bool IsMine);

/// <summary>Bài viết (chủ đề hoặc phản hồi). Bài bị ẩn: người không điều hành nhận <c>Content</c>/<c>AttachmentName</c> null.</summary>
public record ForumPostDto(int PostId, int? ParentPostId, string? Title, string? Content, int AuthorId, string AuthorName,
    string? AuthorBadge, DateTime CreatedAt, DateTime? EditedAt, string? AttachmentName, bool IsHidden, string? HiddenReason,
    bool IsAccepted, bool CanEdit, bool CanHide);

public record TopicDetail(ForumBoard Board, ForumPostDto Topic, bool IsPinned, int? AcceptedReplyId, string? AcceptedByName,
    bool AcceptedByStaff, bool CanReply, string? ReplyBlock, bool CanAccept, bool CanPin, List<ForumPostDto> Replies);

/// <summary>Tạo chủ đề (multipart): văn bản thuần + tối đa một tệp (PL-07).</summary>
public class CreateTopicForm
{
    [Required] public int CourseId { get; set; }
    public int? ClassId { get; set; }
    [MaxLength(ForumRules.TitleMax)] public string? Title { get; set; }
    public string? Content { get; set; }
    public IFormFile? File { get; set; }
}

public class ReplyForm
{
    public string? Content { get; set; }
    public IFormFile? File { get; set; }
}

/// <summary>Sửa bài của mình: gửi tệp mới để thay, hoặc <c>RemoveAttachment</c> để gỡ tệp.</summary>
public class EditPostForm
{
    [MaxLength(ForumRules.TitleMax)] public string? Title { get; set; }
    public string? Content { get; set; }
    public IFormFile? File { get; set; }
    public bool RemoveAttachment { get; set; }
}

public record AcceptRequest(int? ReplyId);
public record PinRequest(bool Pinned);
public record HideRequest(string? Reason);

/// <summary>
/// Diễn đàn khóa/lớp (F05, FR05-01 → FR05-07). Chủ đề và phản hồi chung bảng ForumPosts (S-13); ghim/ẩn/chấp nhận ghi
/// AuditLogs (<c>POST_PIN</c>, <c>POST_HIDE</c>, <c>POST_ACCEPT</c>…), không lưu thành cột. Thao tác điều hành cập nhật bằng
/// <c>ExecuteUpdate</c> để <c>UpdatedAt</c> chỉ phản ánh lần tác giả tự sửa bài ("đã sửa").
/// </summary>
[ApiController]
[Route("api/forum")]
[Authorize]
public class ForumController(AppDbContext db, ForumService forum, FileStorage storage, AuditService audit, Notifier notifier)
    : ControllerBase
{
    private const string Entity = "ForumPost";
    private const long MaxRequest = ForumRules.AttachmentMaxBytes + 1024 * 1024;

    // ───────── Diễn đàn ─────────

    /// <summary>
    /// Diễn đàn tôi tham gia: khóa/lớp đã ghi danh, khóa/lớp được phân công dạy; QLĐT với <c>all=true</c> thấy mọi diễn đàn.
    /// Diễn đàn đã tắt chỉ hiện với người điều hành.
    /// </summary>
    [HttpGet("boards")]
    public async Task<List<ForumBoard>> Boards([FromQuery] BoardQuery f, CancellationToken ct)
    {
        var uid = forum.UserId;
        var all = f.All && forum.IsManager;
        var enrolls = await db.Enrollments.Where(e => e.UserId == uid)
            .Select(e => new { e.CourseId, e.ClassId, e.Status }).ToListAsync(ct);
        var assigns = User.IsInRole(RoleCodes.Instructor)
            ? await db.InstructorAssignments.Where(a => a.UserId == uid).Select(a => new { a.CourseId, a.ClassId }).ToListAsync(ct)
            : [];
        var contentCourses = assigns.Where(a => a.CourseId != null).Select(a => a.CourseId!.Value).ToHashSet();
        var teachClasses = assigns.Where(a => a.ClassId != null).Select(a => a.ClassId!.Value).ToHashSet();

        var classIds = enrolls.Where(e => e.ClassId != null).Select(e => e.ClassId!.Value).Concat(teachClasses).ToHashSet();
        var classes = await db.Classes.AsNoTracking()
            .Where(k => all || classIds.Contains(k.ClassId) || contentCourses.Contains(k.CourseId)).ToListAsync(ct);
        var courseIds = enrolls.Select(e => e.CourseId).Concat(contentCourses)
            .Concat(classes.Where(k => teachClasses.Contains(k.ClassId)).Select(k => k.CourseId)).ToHashSet();
        var courses = await db.Courses.AsNoTracking().Where(c => all || courseIds.Contains(c.CourseId)).ToListAsync(ct);
        var courseById = courses.ToDictionary(c => c.CourseId);
        var statsCourseIds = courses.Select(c => c.CourseId).ToList();
        var stats = await StatsQuery(db.ForumPosts.Where(p => all || statsCourseIds.Contains(p.CourseId))).ToListAsync(ct);

        var result = new List<ForumBoard>();
        foreach (var c in courses)
        {
            var mine = enrolls.Where(e => e.CourseId == c.CourseId).ToList();
            var m = new ForumMembership(forum.IsManager, contentCourses.Contains(c.CourseId),
                classes.Any(k => k.CourseId == c.CourseId && teachClasses.Contains(k.ClassId)),
                mine.Count > 0, mine.Any(e => EnrollmentStatus.Active.Contains(e.Status)));
            var s = stats.FirstOrDefault(x => x.CourseId == c.CourseId && x.ClassId == null);
            Add(c, null, m, s?.Topics ?? 0, s?.Last);
        }
        foreach (var k in classes)
        {
            if (!courseById.TryGetValue(k.CourseId, out var c)) continue;
            var mine = enrolls.Where(e => e.ClassId == k.ClassId).ToList();
            var m = new ForumMembership(forum.IsManager, contentCourses.Contains(k.CourseId) || teachClasses.Contains(k.ClassId), false,
                mine.Count > 0, mine.Any(e => EnrollmentStatus.Active.Contains(e.Status)));
            var s = stats.FirstOrDefault(x => x.ClassId == k.ClassId);
            Add(c, k, m, s?.Topics ?? 0, s?.Last);
        }

        var key = TextFold.Fold(f.Keyword?.Trim());
        return result
            .Where(b => key.Length == 0 || TextFold.Fold($"{b.CourseCode} {b.CourseName} {b.ClassCode} {b.ClassName}").Contains(key))
            .OrderByDescending(b => b.LastActivityAt ?? DateTime.MinValue).ThenBy(b => b.CourseCode).ThenBy(b => b.ClassCode)
            .ToList();

        void Add(Course c, Class? k, ForumMembership m, int topics, DateTime? last)
        {
            var a = ForumRules.Evaluate(m, k?.ForumEnabled ?? c.ForumEnabled, k?.ForumReadOnly ?? c.ForumReadOnly);
            // QLĐT không ở chế độ "tất cả": chỉ hiện diễn đàn mình là thành viên, không phải mọi diễn đàn.
            if (!a.CanView || (m.IsManager && !all && !m.IsModerator && !m.IsParticipantInstructor && !m.HasEnrollment)) return;
            result.Add(ToBoard(c, k, a, forum.IsManager, topics, last));
        }
    }

    [HttpGet("board")]
    public async Task<ForumBoard> Board([FromQuery] int courseId, [FromQuery] int? classId, CancellationToken ct) =>
        await BoardOf(await forum.LoadAsync(courseId, classId, ct), ct);

    /// <summary>Bật/tắt và chỉ đọc (FR05-01, FR05-07) — chỉ QLĐT. Ghi AuditLogs <c>FORUM_SETTINGS</c> kèm giá trị cũ.</summary>
    [HttpPut("board")]
    [Authorize(Roles = RoleCodes.TrainingManager)]
    public async Task<ForumBoard> Configure(BoardSettingsRequest req, CancellationToken ct)
    {
        var b = await forum.LoadAsync(req.CourseId, req.ClassId, ct);
        var old = new { enabled = b.Enabled, readOnly = b.ReadOnly };
        if (b.Class is { } k) { k.ForumEnabled = req.Enabled; k.ForumReadOnly = req.ReadOnly; }
        else { b.Course.ForumEnabled = req.Enabled; b.Course.ForumReadOnly = req.ReadOnly; }
        audit.Log("FORUM_SETTINGS", b.Class is null ? "Course" : "Class", b.ClassId ?? b.CourseId,
            data: new { old, enabled = req.Enabled, readOnly = req.ReadOnly });
        await db.SaveChangesAsync(ct);
        return await BoardOf(await forum.LoadAsync(req.CourseId, req.ClassId, ct), ct);
    }

    // ───────── Chủ đề ─────────

    /// <summary>Danh sách chủ đề (FR05-02): ghim lên đầu, rồi theo hoạt động gần nhất; tìm không dấu trong tiêu đề và nội dung.</summary>
    [HttpGet("topics")]
    public async Task<PagedResult<TopicListItem>> Topics([FromQuery] TopicQuery f, CancellationToken ct)
    {
        var b = await forum.LoadAsync(f.CourseId, f.ClassId, ct);
        var uid = forum.UserId;
        var q = db.ForumPosts.AsNoTracking().Where(p => p.CourseId == f.CourseId && p.ClassId == f.ClassId && p.ParentPostId == null);
        if (!b.Access.CanModerate) q = q.Where(p => !p.IsHidden);
        foreach (var t in DocumentRules.SearchTerms(f.Keyword))
        {
            var term = t;
            q = q.Where(p => EF.Functions.Collate(p.Title!, DocumentSearch.AccentInsensitive).Contains(term)
                             || EF.Functions.Collate(p.Content, DocumentSearch.AccentInsensitive).Contains(term));
        }
        q = f.Filter?.ToUpperInvariant() switch
        {
            "MINE" => q.Where(p => p.CreatedBy == uid),
            "UNANSWERED" => q.Where(p => !db.ForumPosts.Any(r => r.ParentPostId == p.PostId && !r.IsHidden)),
            "UNRESOLVED" => q.Where(p => p.AcceptedReplyId == null),
            "RESOLVED" => q.Where(p => p.AcceptedReplyId != null),
            "PINNED" => q.Where(p => p.IsPinned),
            _ => q,
        };
        var page = await q
            .Select(p => new
            {
                Post = p,
                Replies = db.ForumPosts.Count(r => r.ParentPostId == p.PostId && !r.IsHidden),
                LastReply = db.ForumPosts.Where(r => r.ParentPostId == p.PostId && !r.IsHidden).Max(r => (DateTime?)r.CreatedAt),
                Author = db.Users.Where(u => u.UserId == p.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
            })
            .OrderByDescending(x => x.Post.IsPinned).ThenByDescending(x => x.LastReply ?? x.Post.CreatedAt).ThenByDescending(x => x.Post.PostId)
            .ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);
        var badges = await forum.BadgesAsync(b, page.Items.Select(x => x.Post.CreatedBy ?? 0), ct);
        return new PagedResult<TopicListItem>(page.Items.Select(x =>
        {
            var p = x.Post;
            var author = p.CreatedBy ?? 0;
            return new TopicListItem(p.PostId, p.Title ?? "", Excerpt(p.Content), author, x.Author ?? "", badges.GetValueOrDefault(author),
                p.CreatedAt, ForumRules.LastActivity(p.CreatedAt, x.LastReply), x.Replies, p.IsPinned, p.IsHidden,
                p.AcceptedReplyId != null, p.AttachmentPath != null, author == uid);
        }).ToList(), page.Total, page.Page, page.PageSize);
    }

    /// <summary>Tạo chủ đề (FR05-03): diễn đàn phải đang mở và người tạo còn quyền đăng; GV phụ trách nhận thông báo.</summary>
    [HttpPost("topics")]
    [RequestSizeLimit(MaxRequest)]
    public async Task<TopicDetail> CreateTopic([FromForm] CreateTopicForm form, CancellationToken ct)
    {
        var b = await forum.LoadAsync(form.CourseId, form.ClassId, ct);
        EnsureCanPost(b);
        if (ForumRules.ValidateText(true, form.Title, form.Content) is { } error) throw new BusinessException(error);
        var file = await SaveAttachmentAsync(form.File, b, ct);
        var topic = new ForumPost
        {
            CourseId = b.CourseId, ClassId = b.ClassId, Title = form.Title!.Trim(), Content = ForumRules.CleanContent(form.Content!),
            AttachmentPath = file?.RelativePath, AttachmentName = file?.FileName, CreatedBy = forum.UserId,
        };
        db.ForumPosts.Add(topic);
        await SaveOrDeleteAsync(file, ct);
        notifier.Send(await forum.InstructorsAsync(b, ct), NotificationTypes.ForumReply,
            $"Chủ đề mới trong diễn đàn {b.Label}: {topic.Title}", Excerpt(topic.Content), NotificationRefs.ForumPost, topic.PostId);
        await db.SaveChangesAsync(ct);
        return await DetailAsync(topic.PostId, b, ct);
    }

    [HttpGet("topics/{id:int}")]
    public async Task<TopicDetail> Topic(int id, CancellationToken ct)
    {
        var (topic, b) = await forum.LoadTopicAsync(id, ct);
        return await DetailAsync(topic.PostId, b, ct);
    }

    /// <summary>
    /// Phản hồi (FR05-04). Thông báo mặc định cho người tạo chủ đề, người đã phản hồi và GV phụ trách (không có theo dõi — X-04).
    /// </summary>
    [HttpPost("topics/{id:int}/replies")]
    [RequestSizeLimit(MaxRequest)]
    public async Task<TopicDetail> Reply(int id, [FromForm] ReplyForm form, CancellationToken ct)
    {
        var (topic, b) = await forum.LoadTopicAsync(id, ct);
        EnsureCanPost(b);
        if (ForumRules.ReplyBlock(b.Access, topic.IsHidden) is { } block)
            throw new BusinessException(block, StatusCodes.Status409Conflict, "TOPIC_HIDDEN");
        if (ForumRules.ValidateText(false, null, form.Content) is { } error) throw new BusinessException(error);
        var uid = forum.UserId;
        var previous = await db.ForumPosts.Where(r => r.ParentPostId == topic.PostId && !r.IsHidden && r.CreatedBy != null)
            .Select(r => r.CreatedBy!.Value).Distinct().ToListAsync(ct);
        var file = await SaveAttachmentAsync(form.File, b, ct);
        var reply = new ForumPost
        {
            CourseId = topic.CourseId, ClassId = topic.ClassId, ParentPostId = topic.PostId, Content = ForumRules.CleanContent(form.Content!),
            AttachmentPath = file?.RelativePath, AttachmentName = file?.FileName, CreatedBy = uid,
        };
        db.ForumPosts.Add(reply);
        var me = await db.Users.Where(u => u.UserId == uid).Select(u => u.FullName).SingleAsync(ct);
        var recipients = ForumRules.ReplyRecipients(topic.CreatedBy ?? 0, previous, await forum.InstructorsAsync(b, ct), uid);
        notifier.Send(recipients.Where(r => r != 0), NotificationTypes.ForumReply, $"{me} đã phản hồi chủ đề: {topic.Title}",
            Excerpt(reply.Content), NotificationRefs.ForumPost, topic.PostId);
        await SaveOrDeleteAsync(file, ct);
        return await DetailAsync(topic.PostId, b, ct);
    }

    /// <summary>Sửa bài của chính mình (FR05-04); thay hoặc gỡ tệp đính kèm. Tệp cũ bị xóa sau khi lưu.</summary>
    [HttpPut("posts/{id:int}")]
    [RequestSizeLimit(MaxRequest)]
    public async Task<TopicDetail> Edit(int id, [FromForm] EditPostForm form, CancellationToken ct)
    {
        var p = await db.ForumPosts.SingleOrDefaultAsync(x => x.PostId == id, ct) ?? throw PostNotFound();
        var (topic, b) = await forum.LoadTopicAsync(p.ParentPostId ?? p.PostId, ct);
        var isAuthor = p.CreatedBy == forum.UserId;
        if (ForumRules.EditBlock(isAuthor, b.Access, p.IsHidden) is { } block)
        {
            if (!isAuthor || (b.Enabled && !b.ReadOnly && !p.IsHidden)) throw ForumService.Forbidden(block);
            throw new BusinessException(block, StatusCodes.Status409Conflict, p.IsHidden ? "POST_HIDDEN" : "FORUM_READ_ONLY");
        }
        var isTopic = p.ParentPostId == null;
        if (ForumRules.ValidateText(isTopic, isTopic ? form.Title : null, form.Content) is { } error) throw new BusinessException(error);
        if (isTopic) p.Title = form.Title!.Trim();
        p.Content = ForumRules.CleanContent(form.Content!);

        var oldPath = p.AttachmentPath;
        var file = await SaveAttachmentAsync(form.File, b, ct);
        if (file is not null) { p.AttachmentPath = file.RelativePath; p.AttachmentName = file.FileName; }
        else if (form.RemoveAttachment) { p.AttachmentPath = null; p.AttachmentName = null; }
        await SaveOrDeleteAsync(file, ct);
        if (oldPath is not null && oldPath != p.AttachmentPath) storage.Delete(oldPath);
        return await DetailAsync(topic.PostId, b, ct);
    }

    /// <summary>Tải tệp đính kèm — kiểm tra quyền xem diễn đàn mỗi lần (AT-12); tệp của bài bị ẩn chỉ người điều hành tải được.</summary>
    [HttpGet("posts/{id:int}/attachment")]
    public async Task<IActionResult> Attachment(int id, CancellationToken ct)
    {
        var p = await db.ForumPosts.AsNoTracking().SingleOrDefaultAsync(x => x.PostId == id, ct) ?? throw PostNotFound();
        var (_, b) = await forum.LoadTopicAsync(p.ParentPostId ?? p.PostId, ct);
        if (p.AttachmentPath is null || (p.IsHidden && !b.Access.CanModerate) || !storage.Exists(p.AttachmentPath))
            throw new BusinessException("Không tìm thấy tệp đính kèm.", StatusCodes.Status404NotFound);
        var r = PhysicalFile(storage.Resolve(p.AttachmentPath), FileStorage.ContentType(p.AttachmentPath), enableRangeProcessing: true);
        if (!p.AttachmentPath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) r.FileDownloadName = p.AttachmentName;
        return r;
    }

    // ───────── Giải đáp, điều hành ─────────

    /// <summary>
    /// Đánh dấu/bỏ đánh dấu câu trả lời được chấp nhận (FR05-05): người tạo chủ đề hoặc người điều hành (GV xác nhận chuyên môn).
    /// Ghi AuditLogs <c>POST_ACCEPT</c>/<c>POST_UNACCEPT</c>; người được chọn nhận thông báo.
    /// </summary>
    [HttpPut("topics/{id:int}/accept")]
    public async Task<TopicDetail> Accept(int id, AcceptRequest req, CancellationToken ct)
    {
        var (topic, b) = await forum.LoadTopicAsync(id, ct);
        var isAuthor = topic.CreatedBy == forum.UserId;
        var reply = req.ReplyId is { } rid ? await db.ForumPosts.AsNoTracking().SingleOrDefaultAsync(x => x.PostId == rid, ct) : null;
        if (ForumRules.AcceptBlock(isAuthor, b.Access, topic.PostId, reply?.ParentPostId, reply?.IsHidden ?? false, req.ReplyId is null) is { } block)
        {
            if (!b.Access.CanModerate && !isAuthor) throw ForumService.Forbidden(block);
            if (!b.Access.CanModerate && !b.Access.CanPost) throw new BusinessException(block, StatusCodes.Status409Conflict, "FORUM_READ_ONLY");
            throw new BusinessException(block, StatusCodes.Status400BadRequest, "INVALID_REPLY");
        }
        if (topic.IsHidden) throw new BusinessException("Chủ đề đã bị ẩn.", StatusCodes.Status409Conflict, "TOPIC_HIDDEN");
        if (topic.AcceptedReplyId == req.ReplyId) return await DetailAsync(topic.PostId, b, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.ForumPosts.Where(x => x.PostId == topic.PostId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AcceptedReplyId, req.ReplyId), ct);
        audit.Log(req.ReplyId is null ? "POST_UNACCEPT" : "POST_ACCEPT", Entity, topic.PostId,
            data: new { replyId = req.ReplyId, previous = topic.AcceptedReplyId, byModerator = b.Access.CanModerate });
        if (reply?.CreatedBy is { } author)
            notifier.Send([author], NotificationTypes.ForumReply, $"Câu trả lời của bạn được chọn là giải đáp cho chủ đề: {topic.Title}",
                null, NotificationRefs.ForumPost, topic.PostId);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await DetailAsync(topic.PostId, b, ct);
    }

    /// <summary>Ghim/bỏ ghim chủ đề (FR05-06) — người điều hành. AuditLogs <c>POST_PIN</c>/<c>POST_UNPIN</c>.</summary>
    [HttpPut("topics/{id:int}/pin")]
    public async Task<TopicDetail> Pin(int id, PinRequest req, CancellationToken ct)
    {
        var (topic, b) = await forum.LoadTopicAsync(id, ct);
        EnsureModerator(b);
        if (topic.IsPinned != req.Pinned)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.ForumPosts.Where(x => x.PostId == topic.PostId).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsPinned, req.Pinned), ct);
            audit.Log(req.Pinned ? "POST_PIN" : "POST_UNPIN", Entity, topic.PostId);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        return await DetailAsync(topic.PostId, b, ct);
    }

    /// <summary>
    /// Ẩn bài vi phạm (FR05-06): lý do bắt buộc → AuditLogs <c>POST_HIDE</c>; tác giả nhận thông báo. Ẩn phản hồi đang là
    /// câu trả lời được chấp nhận thì bỏ đánh dấu (C-06: câu trả lời được chọn không bị ẩn).
    /// </summary>
    [HttpPost("posts/{id:int}/hide")]
    public async Task<TopicDetail> Hide(int id, HideRequest req, CancellationToken ct)
    {
        var p = await db.ForumPosts.AsNoTracking().SingleOrDefaultAsync(x => x.PostId == id, ct) ?? throw PostNotFound();
        var (topic, b) = await forum.LoadTopicAsync(p.ParentPostId ?? p.PostId, ct);
        EnsureModerator(b);
        var reason = req.Reason?.Trim();
        if (string.IsNullOrEmpty(reason)) throw new BusinessException("Cần nhập lý do ẩn bài.");
        if (reason.Length > ForumRules.HideReasonMax) throw new BusinessException($"Lý do tối đa {ForumRules.HideReasonMax} ký tự.");
        if (p.IsHidden) throw new BusinessException("Bài viết đã bị ẩn.", StatusCodes.Status409Conflict, "POST_HIDDEN");

        var wasAccepted = p.ParentPostId != null && topic.AcceptedReplyId == p.PostId;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.ForumPosts.Where(x => x.PostId == p.PostId).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsHidden, true), ct);
        if (wasAccepted)
            await db.ForumPosts.Where(x => x.PostId == topic.PostId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.AcceptedReplyId, (int?)null), ct);
        audit.Log("POST_HIDE", Entity, p.PostId, note: reason, data: new { topicId = topic.PostId, wasAccepted });
        if (p.CreatedBy is { } author)
            notifier.Send([author], NotificationTypes.ForumReply,
                p.ParentPostId is null ? $"Chủ đề \"{topic.Title}\" của bạn đã bị ẩn" : $"Phản hồi của bạn trong chủ đề \"{topic.Title}\" đã bị ẩn",
                $"Lý do: {reason}", NotificationRefs.ForumPost, topic.PostId);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await DetailAsync(topic.PostId, b, ct);
    }

    [HttpPost("posts/{id:int}/unhide")]
    public async Task<TopicDetail> Unhide(int id, CancellationToken ct)
    {
        var p = await db.ForumPosts.AsNoTracking().SingleOrDefaultAsync(x => x.PostId == id, ct) ?? throw PostNotFound();
        var (topic, b) = await forum.LoadTopicAsync(p.ParentPostId ?? p.PostId, ct);
        EnsureModerator(b);
        if (p.IsHidden)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.ForumPosts.Where(x => x.PostId == p.PostId).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsHidden, false), ct);
            audit.Log("POST_UNHIDE", Entity, p.PostId, data: new { topicId = topic.PostId });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        return await DetailAsync(topic.PostId, b, ct);
    }

    // ───────── Dựng kết quả ─────────

    private async Task<TopicDetail> DetailAsync(int topicId, BoardState b, CancellationToken ct)
    {
        var uid = forum.UserId;
        var mod = b.Access.CanModerate;
        var topic = await db.ForumPosts.AsNoTracking().SingleAsync(x => x.PostId == topicId, ct);
        var replies = await db.ForumPosts.AsNoTracking().Where(r => r.ParentPostId == topicId)
            .OrderBy(r => r.CreatedAt).ThenBy(r => r.PostId).ToListAsync(ct);
        var posts = replies.Prepend(topic).ToList();

        long topicKey = topicId;
        var lastAccept = topic.AcceptedReplyId is null ? null : await db.AuditLogs.AsNoTracking()
            .Where(a => a.EntityType == Entity && a.EntityId == topicKey && a.Action == "POST_ACCEPT")
            .OrderByDescending(a => a.AuditLogId).Select(a => a.UserId).FirstOrDefaultAsync(ct);

        var userIds = posts.Select(p => p.CreatedBy ?? 0).Append(lastAccept ?? 0).Distinct().ToList();
        var names = await db.Users.Where(u => userIds.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId, u => u.FullName, ct);
        var badges = await forum.BadgesAsync(b, userIds, ct);

        var reasons = new Dictionary<long, string?>();
        if (mod)
        {
            var hidden = posts.Where(p => p.IsHidden).Select(p => (long)p.PostId).ToList();
            if (hidden.Count > 0)
                reasons = (await db.AuditLogs.AsNoTracking()
                        .Where(a => a.EntityType == Entity && a.Action == "POST_HIDE" && hidden.Contains(a.EntityId!.Value))
                        .Select(a => new { a.AuditLogId, a.EntityId, a.Note }).ToListAsync(ct))
                    .GroupBy(a => a.EntityId!.Value).ToDictionary(g => g.Key, g => g.MaxBy(a => a.AuditLogId)!.Note);
        }

        ForumPostDto Map(ForumPost p)
        {
            var show = !p.IsHidden || mod;
            var author = p.CreatedBy ?? 0;
            return new ForumPostDto(p.PostId, p.ParentPostId, p.Title, show ? p.Content : null, author, names.GetValueOrDefault(author, ""),
                badges.GetValueOrDefault(author), p.CreatedAt, p.UpdatedAt, show ? p.AttachmentName : null, p.IsHidden,
                reasons.GetValueOrDefault(p.PostId), topic.AcceptedReplyId == p.PostId,
                ForumRules.EditBlock(author == uid, b.Access, p.IsHidden) is null, mod);
        }

        var replyBlock = ForumRules.ReplyBlock(b.Access, topic.IsHidden);
        var canAccept = !topic.IsHidden && (mod || (topic.CreatedBy == uid && b.Access.CanPost));
        return new TopicDetail(await BoardOf(b, ct), Map(topic), topic.IsPinned, topic.AcceptedReplyId,
            lastAccept is { } by ? names.GetValueOrDefault(by) : null, lastAccept is { } s && badges.ContainsKey(s),
            replyBlock is null, replyBlock, canAccept, mod, replies.Select(Map).ToList());
    }

    private async Task<ForumBoard> BoardOf(BoardState b, CancellationToken ct)
    {
        var s = await StatsQuery(db.ForumPosts.Where(p => p.CourseId == b.CourseId && p.ClassId == b.ClassId)).FirstOrDefaultAsync(ct);
        return ToBoard(b.Course, b.Class, b.Access, forum.IsManager, s?.Topics ?? 0, s?.Last);
    }

    private sealed record BoardStats(int CourseId, int? ClassId, int Topics, DateTime Last);

    private static IQueryable<BoardStats> StatsQuery(IQueryable<ForumPost> posts) =>
        posts.Where(p => !p.IsHidden).GroupBy(p => new { p.CourseId, p.ClassId })
            .Select(g => new BoardStats(g.Key.CourseId, g.Key.ClassId, g.Count(p => p.ParentPostId == null), g.Max(p => p.CreatedAt)));

    private static ForumBoard ToBoard(Course c, Class? k, ForumAccess a, bool canConfigure, int topics, DateTime? last) =>
        new(k is null ? "COURSE" : "CLASS", c.CourseId, c.Code, c.Name, c.DeliveryMode, k?.ClassId, k?.Code, k?.Name, k?.Status,
            k?.ForumEnabled ?? c.ForumEnabled, k?.ForumReadOnly ?? c.ForumReadOnly, a.CanModerate, a.CanPost, a.PostBlock,
            canConfigure, topics, last);

    private static void EnsureCanPost(BoardState b)
    {
        if (b.Access.CanPost) return;
        if (!b.Enabled || b.ReadOnly) throw new BusinessException(b.Access.PostBlock!, StatusCodes.Status409Conflict, "FORUM_READ_ONLY");
        throw ForumService.Forbidden(b.Access.PostBlock);
    }

    private static void EnsureModerator(BoardState b)
    {
        if (!b.Access.CanModerate) throw ForumService.Forbidden("Chỉ GV phụ trách hoặc QLĐT được điều hành diễn đàn.");
    }

    private async Task<StoredFile?> SaveAttachmentAsync(IFormFile? file, BoardState b, CancellationToken ct)
    {
        if (file is null) return null;
        if (file.Length > ForumRules.AttachmentMaxBytes)
            throw new BusinessException($"Tệp đính kèm diễn đàn tối đa {ForumRules.AttachmentMaxBytes / 1024 / 1024} MB.");
        var folder = b.ClassId is { } cid ? $"forum/{b.CourseId}/class-{cid}" : $"forum/{b.CourseId}";
        return await storage.SaveAsync(file, folder, null, ct);
    }

    /// <summary>Lưu; lỗi thì xóa tệp vừa ghi để không còn tệp mồ côi.</summary>
    private async Task SaveOrDeleteAsync(StoredFile? file, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch
        {
            if (file is not null) storage.Delete(file.RelativePath);
            throw;
        }
    }

    private static BusinessException PostNotFound() => new("Không tìm thấy bài viết.", StatusCodes.Status404NotFound);

    private static string Excerpt(string content)
    {
        var flat = content.Replace('\n', ' ').Trim();
        return flat.Length <= 200 ? flat : flat[..199] + "…";
    }
}
