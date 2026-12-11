using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Common;

/// <summary>
/// Thông báo trong ứng dụng (FR01-05). Chỉ thêm vào DbContext — lưu cùng SaveChanges của thao tác nghiệp vụ,
/// nên thông báo không tồn tại nếu thao tác thất bại. Không gửi email (làm gọn S3).
/// </summary>
public class Notifier(AppDbContext db, ICurrentUser me)
{
    /// <summary>Gửi tới danh sách người nhận; bỏ qua chính người thực hiện thao tác (trừ khi <paramref name="includeActor"/>).</summary>
    public void Send(IEnumerable<int> userIds, string type, string title, string? content = null,
        string? refType = null, int? refId = null, bool includeActor = false)
    {
        var now = DateTime.UtcNow;
        foreach (var uid in userIds.Distinct().Where(u => includeActor || u != me.UserId))
        {
            db.Notifications.Add(new Notification
            {
                UserId = uid, Type = type, Title = Cut(title, 200), Content = content is null ? null : Cut(content, 1000),
                RefType = refType, RefId = refId, CreatedAt = now,
            });
        }
    }

    /// <summary>Mọi QLĐT đang hoạt động.</summary>
    public Task<List<int>> TrainingManagersAsync(CancellationToken ct) =>
        db.Users.Where(u => u.Status == UserStatus.Active && u.Roles.Any(r => r.RoleCode == RoleCodes.TrainingManager))
            .Select(u => u.UserId).ToListAsync(ct);

    /// <summary>GV được phân công nội dung khóa.</summary>
    public Task<List<int>> CourseInstructorsAsync(int courseId, CancellationToken ct) =>
        db.InstructorAssignments.Where(a => a.CourseId == courseId).Select(a => a.UserId).ToListAsync(ct);

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
