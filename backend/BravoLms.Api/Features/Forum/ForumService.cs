using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Forum;

/// <summary>Một diễn đàn đã nạp: khóa (diễn đàn chung) hoặc lớp (diễn đàn riêng), kèm quyền của người đang đăng nhập.</summary>
public record BoardState(Course Course, Class? Class, ForumMembership Membership, ForumAccess Access)
{
    public int CourseId => Course.CourseId;
    public int? ClassId => Class?.ClassId;
    public bool Enabled => Class?.ForumEnabled ?? Course.ForumEnabled;
    public bool ReadOnly => Class?.ForumReadOnly ?? Course.ForumReadOnly;
    public string Label => Class is null ? $"{Course.Code} – {Course.Name}" : $"lớp {Class.Code} – {Class.Name}";
}

/// <summary>
/// Nạp diễn đàn và xét quyền (BR-12, FR05-02, AT-12). Mỗi khóa tối đa một diễn đàn chung (<c>ClassId</c> NULL),
/// mỗi lớp tối đa một diễn đàn riêng (X-05) — diễn đàn được định danh bằng (CourseId, ClassId), không có bảng riêng.
/// </summary>
public class ForumService(AppDbContext db, ICurrentUser me)
{
    public int UserId => me.UserId ?? throw new BusinessException("Chưa đăng nhập.", StatusCodes.Status401Unauthorized);
    public bool IsManager => me.IsInRole(RoleCodes.TrainingManager);

    public static BusinessException Forbidden(string? message = null) =>
        new(message ?? "Bạn không có quyền truy cập diễn đàn này.", StatusCodes.Status403Forbidden, "FORUM_FORBIDDEN");

    public static BusinessException TopicNotFound() =>
        new("Không tìm thấy chủ đề.", StatusCodes.Status404NotFound);

    /// <summary>Nạp diễn đàn; lớp phải thuộc đúng khóa (BR-12); người không xem được → 403.</summary>
    public async Task<BoardState> LoadAsync(int courseId, int? classId, CancellationToken ct)
    {
        var course = await db.Courses.SingleOrDefaultAsync(c => c.CourseId == courseId, ct)
                     ?? throw new BusinessException("Không tìm thấy khóa đào tạo.", StatusCodes.Status404NotFound);
        Class? cls = null;
        if (classId is { } cid)
        {
            cls = await db.Classes.SingleOrDefaultAsync(c => c.ClassId == cid, ct)
                  ?? throw new BusinessException("Không tìm thấy lớp.", StatusCodes.Status404NotFound);
            if (cls.CourseId != courseId)
                throw new BusinessException("Lớp không thuộc khóa đào tạo này.", StatusCodes.Status400BadRequest, "CLASS_COURSE_MISMATCH");
        }
        var m = await MembershipAsync(courseId, classId, ct);
        var access = ForumRules.Evaluate(m, cls?.ForumEnabled ?? course.ForumEnabled, cls?.ForumReadOnly ?? course.ForumReadOnly);
        if (!access.CanView) throw Forbidden(access.PostBlock == ForumRules.ClosedMessage ? ForumRules.ClosedMessage : null);
        return new BoardState(course, cls, m, access);
    }

    /// <summary>Nạp chủ đề (không phải phản hồi) và diễn đàn của nó. Chủ đề bị ẩn chỉ người điều hành thấy, người khác nhận 404.</summary>
    public async Task<(ForumPost Topic, BoardState Board)> LoadTopicAsync(int topicId, CancellationToken ct)
    {
        var topic = await db.ForumPosts.SingleOrDefaultAsync(p => p.PostId == topicId && p.ParentPostId == null, ct)
                    ?? throw TopicNotFound();
        var board = await LoadAsync(topic.CourseId, topic.ClassId, ct);
        if (topic.IsHidden && !board.Access.CanModerate) throw TopicNotFound();
        return (topic, board);
    }

    /// <summary>
    /// Vai trò của người đang đăng nhập với diễn đàn. GV: phụ trách nội dung khóa → điều hành diễn đàn chung và mọi diễn đàn lớp
    /// của khóa; GV lớp → điều hành diễn đàn lớp đó, tham gia diễn đàn chung. Học viên: ghi danh vào khóa (mọi lớp, mọi phiên bản)
    /// hoặc đúng lớp.
    /// </summary>
    public async Task<ForumMembership> MembershipAsync(int courseId, int? classId, CancellationToken ct)
    {
        var uid = UserId;
        bool moderator = false, participant = false;
        if (me.IsInRole(RoleCodes.Instructor))
        {
            var assigns = await db.InstructorAssignments
                .Where(a => a.UserId == uid && (a.CourseId == courseId
                                                || db.Classes.Any(c => c.ClassId == a.ClassId && c.CourseId == courseId)))
                .Select(a => new { a.CourseId, a.ClassId }).ToListAsync(ct);
            var content = assigns.Any(a => a.CourseId == courseId);
            moderator = content || (classId is not null && assigns.Any(a => a.ClassId == classId));
            participant = classId is null && assigns.Any(a => a.ClassId is not null);
        }
        var statuses = await db.Enrollments
            .Where(e => e.UserId == uid && (classId == null ? e.CourseId == courseId : e.ClassId == classId))
            .Select(e => e.Status).ToListAsync(ct);
        return new ForumMembership(IsManager, moderator, participant, statuses.Count > 0,
            statuses.Any(s => EnrollmentStatus.Active.Contains(s)));
    }

    /// <summary>
    /// GV phụ trách diễn đàn — nhận thông báo chủ đề/phản hồi mới (FR05-04): diễn đàn chung → GV nội dung khóa;
    /// diễn đàn lớp → GV của lớp.
    /// </summary>
    public Task<List<int>> InstructorsAsync(BoardState b, CancellationToken ct) =>
        b.ClassId is { } cid
            ? db.InstructorAssignments.Where(a => a.ClassId == cid).Select(a => a.UserId).Distinct().ToListAsync(ct)
            : db.InstructorAssignments.Where(a => a.CourseId == b.CourseId).Select(a => a.UserId).Distinct().ToListAsync(ct);

    /// <summary>
    /// Người được gắn nhãn khi đăng bài: GV (nội dung khóa, hoặc dạy lớp — diễn đàn chung: lớp bất kỳ của khóa) và QLĐT.
    /// </summary>
    public async Task<Dictionary<int, string>> BadgesAsync(BoardState b, IEnumerable<int> authorIds, CancellationToken ct)
    {
        var ids = authorIds.Distinct().ToList();
        var gv = await db.InstructorAssignments
            .Where(a => ids.Contains(a.UserId) && (a.CourseId == b.CourseId
                        || (b.ClassId == null ? db.Classes.Any(c => c.ClassId == a.ClassId && c.CourseId == b.CourseId) : a.ClassId == b.ClassId)))
            .Select(a => a.UserId).Distinct().ToListAsync(ct);
        var tm = await db.UserRoles.Where(r => ids.Contains(r.UserId) && r.RoleCode == RoleCodes.TrainingManager)
            .Select(r => r.UserId).ToListAsync(ct);
        var result = new Dictionary<int, string>();
        foreach (var id in tm) result[id] = "QLĐT";
        foreach (var id in gv) result[id] = "GV";
        return result;
    }
}
