using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Platform;

/// <summary>Link = đường dẫn trang giao diện để mở; trang đích vẫn tự kiểm tra quyền (FR01-05).</summary>
public record NotificationDto(long NotificationId, string Type, string Title, string? Content, string? Link,
    bool IsRead, DateTime CreatedAt);

public record NotificationPage(IReadOnlyList<NotificationDto> Items, int Total, int UnreadCount);

public record UnreadCount(int Count);

/// <summary>FR01-05 Thông báo trong ứng dụng: chỉ người nhận xem và đánh dấu đã đọc thông báo của mình.</summary>
[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController(AppDbContext db, ScopeService scope) : ControllerBase
{
    [HttpGet]
    public async Task<NotificationPage> List([FromQuery] bool unreadOnly = false, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var me = scope.UserId;
        var mine = db.Notifications.AsNoTracking().Where(n => n.UserId == me);
        var query = unreadOnly ? mine.Where(n => !n.IsRead) : mine;
        var paging = new PageQuery(page, pageSize);
        var total = await query.CountAsync(ct);
        var unread = unreadOnly ? total : await mine.CountAsync(n => !n.IsRead, ct);
        var rows = await query.OrderByDescending(n => n.NotificationId)
            .Skip((paging.SafePage - 1) * paging.SafePageSize).Take(paging.SafePageSize)
            .Select(n => new
            {
                n.NotificationId, n.Type, n.Title, n.Content, n.RefType, n.RefId, n.IsRead, n.CreatedAt,
                VersionCourseId = n.RefType == NotificationRefs.CourseVersion
                    ? db.CourseVersions.Where(v => v.CourseVersionId == n.RefId).Select(v => (int?)v.CourseId).FirstOrDefault()
                    : null,
                // Thông báo chấm bài gửi cho người chấm tham chiếu ghi danh của học viên, không phải của người nhận
                OthersEnrollment = n.RefType == NotificationRefs.Enrollment && n.Type == NotificationTypes.Grade
                                   && db.Enrollments.Any(e => e.EnrollmentId == n.RefId && e.UserId != me),
            }).ToListAsync(ct);
        return new NotificationPage(rows.Select(n => new NotificationDto(n.NotificationId, n.Type, n.Title, n.Content,
            n.OthersEnrollment ? "/teach/grading" : LinkOf(n.RefType, n.RefId, n.VersionCourseId), n.IsRead, n.CreatedAt)).ToList(), total, unread);
    }

    /// <summary>Số thông báo chưa đọc — chuông trên thanh tiêu đề gọi lại định kỳ.</summary>
    [HttpGet("unread-count")]
    public async Task<UnreadCount> Unread(CancellationToken ct) =>
        new(await db.Notifications.CountAsync(n => n.UserId == scope.UserId && !n.IsRead, ct));

    [HttpPost("{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id, CancellationToken ct)
    {
        var n = await db.Notifications.SingleOrDefaultAsync(x => x.NotificationId == id && x.UserId == scope.UserId, ct)
                ?? throw new BusinessException("Không tìm thấy thông báo.", StatusCodes.Status404NotFound);
        if (!n.IsRead)
        {
            n.IsRead = true;
            n.ReadAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await db.Notifications.Where(n => n.UserId == scope.UserId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadAt, now), ct);
        return NoContent();
    }

    private static string? LinkOf(string? refType, int? refId, int? versionCourseId) => refType switch
    {
        NotificationRefs.Course => $"/courses/{refId}",
        NotificationRefs.CourseVersion when versionCourseId is not null => $"/courses/{versionCourseId}/versions/{refId}",
        NotificationRefs.Catalog => $"/explore/{refId}",
        NotificationRefs.Document => $"/documents/{refId}",
        NotificationRefs.ForumPost => $"/forum/topics/{refId}",
        NotificationRefs.Class => $"/classes/{refId}",
        NotificationRefs.Session => "/schedule",
        NotificationRefs.LearningPath or NotificationRefs.Assignment => "/my/tasks",
        NotificationRefs.Enrollment => "/my/courses",
        _ => null,
    };
}
