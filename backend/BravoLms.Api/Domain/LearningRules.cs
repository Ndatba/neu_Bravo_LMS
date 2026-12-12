namespace BravoLms.Api.Domain;

/// <summary>Một hoạt động trong phiên bản đang học, đủ để xét khóa/mở và tiến độ.</summary>
public record ActivityFacts(int ActivityId, string ActivityType, bool IsRequired, int? PrerequisiteActivityId, string? Title = null);

/// <summary>Quy tắc học tập Self-paced (FR04-03 → FR04-05, FR04-07). Hàm thuần, có test đơn vị.</summary>
public static class LearningRules
{
    /// <summary>Giây chênh cho phép giữa thời gian thực và đoạn video báo lên (giờ máy chủ làm tròn giây, trễ mạng).</summary>
    public const int HeartbeatToleranceSec = 2;

    /// <summary>Tốc độ phát tối đa được tính (2×).</summary>
    public const double MaxPlaybackRate = 2;

    /// <summary>Một nhịp gửi tính tối đa 60 giây video (máy khách gửi mỗi ~10 giây).</summary>
    public const int MaxHeartbeatSpanSec = 60;

    /// <summary>
    /// Ghi nhận xem video (chặn tua, FR04-04): <c>WatchedSeconds</c> là mốc xa nhất đã xem <b>liên tục</b> từ đầu video.
    /// Đoạn <c>[from, to]</c> chỉ được tính khi bắt đầu không vượt mốc đã xem (tua tới rồi xem tiếp không được tính cho tới khi
    /// xem nối liền tới đó) và chỉ tính phần không dài hơn thời gian thực đã trôi × 2 (+ dung sai, tối đa 60 giây) — gửi đoạn
    /// dài hoặc gửi dồn dập không cộng thêm. Xem lại đoạn cũ không làm tăng mốc.
    /// </summary>
    public static int AdvanceWatched(int watched, double fromSec, double toSec, double elapsedSec, int durationSec)
    {
        if (durationSec <= 0 || toSec <= fromSec || fromSec < 0 || double.IsNaN(fromSec) || double.IsNaN(toSec)) return watched;
        if (fromSec > watched + HeartbeatToleranceSec) return watched; // đoạn chưa nối liền phần đã xem
        var allowed = Math.Min(Math.Max(0, elapsedSec) * MaxPlaybackRate + HeartbeatToleranceSec, MaxHeartbeatSpanSec);
        var end = Math.Min(Math.Min(toSec, fromSec + allowed), durationSec);
        return Math.Max(watched, (int)Math.Floor(end));
    }

    /// <summary>Tỷ lệ xem = WatchedSeconds / VideoDurationSec (đặc tả CSDL mục 3.23).</summary>
    public static decimal WatchPercent(int? watched, int? durationSec) =>
        durationSec is > 0 ? Math.Min(100m, Math.Round((watched ?? 0) * 100m / durationSec.Value, 1)) : 0m;

    public static bool VideoCompleted(int? watched, int? durationSec, byte? minWatchPercent) =>
        durationSec is > 0 && WatchPercent(watched, durationSec) >= (minWatchPercent ?? 90);

    /// <summary>Tài liệu hoàn thành khi xác nhận đọc (nếu cấu hình yêu cầu); không yêu cầu thì hoàn thành khi mở.</summary>
    public static bool DocumentCompleted(bool requireReadConfirm, bool opened, bool readConfirmed) =>
        requireReadConfirm ? readConfirmed : opened || readConfirmed;

    /// <summary>
    /// Lý do hoạt động đang bị khóa (FR04-03) hoặc null nếu mở: tiên quyết chưa hoàn thành.
    /// Trạng thái khóa không lưu mà tính từ tiến độ (đặc tả CSDL mục 3.23).
    /// </summary>
    public static string? LockReason(ActivityFacts activity, IReadOnlyDictionary<int, ActivityFacts> all, ISet<int> completed)
    {
        if (activity.PrerequisiteActivityId is not { } pre || completed.Contains(pre)) return null;
        var title = all.TryGetValue(pre, out var p) ? p.Title : null;
        return $"Cần hoàn thành \"{title ?? $"hoạt động #{pre}"}\" trước.";
    }

    /// <summary>
    /// Bài kế tiếp (FR04-05): hoạt động truy cập gần nhất chưa hoàn thành, nếu không thì hoạt động đầu tiên chưa hoàn thành
    /// và không bị khóa. <paramref name="ordered"/> theo thứ tự chương, hoạt động. Trống = không còn gì để học.
    /// </summary>
    public static int? NextActivity(IReadOnlyCollection<ActivityFacts> ordered, ISet<int> completed, IReadOnlyDictionary<int, DateTime> lastAccess)
    {
        var all = ordered.ToDictionary(a => a.ActivityId);
        var open = ordered.Where(a => !completed.Contains(a.ActivityId) && LockReason(a, all, completed) is null).ToList();
        return (open.Where(a => lastAccess.ContainsKey(a.ActivityId)).MaxBy(a => lastAccess[a.ActivityId]) ?? open.FirstOrDefault())?.ActivityId;
    }

    /// <summary>Tiến độ khóa = số hoạt động bắt buộc đã hoàn thành / tổng hoạt động bắt buộc (FR04-07).</summary>
    public static decimal ProgressPercent(IReadOnlyCollection<ActivityFacts> activities, ISet<int> completed)
    {
        var required = activities.Where(a => a.IsRequired).ToList();
        if (required.Count == 0) return 0m;
        return Math.Round(required.Count(a => completed.Contains(a.ActivityId)) * 100m / required.Count, 2);
    }

    /// <summary>
    /// Khóa hoàn thành khi <b>mọi</b> hoạt động bắt buộc đã hoàn thành theo tiêu chí của từng loại — không phải vì đã mở hết bài
    /// (BR-13, AD04). Khóa không có hoạt động bắt buộc không bao giờ tự hoàn thành.
    /// </summary>
    public static bool CourseCompleted(IReadOnlyCollection<ActivityFacts> activities, ISet<int> completed)
    {
        var required = activities.Where(a => a.IsRequired).ToList();
        return required.Count > 0 && required.All(a => completed.Contains(a.ActivityId));
    }

    /// <summary>
    /// Không còn gì để làm: mọi hoạt động bắt buộc đã hoàn thành hoặc đã chốt điểm (hết lượt làm bài kiểm tra).
    /// <paramref name="settled"/> = đã hoàn thành ∪ đã chốt điểm. Khóa tự học gặp trường hợp này mà chưa hoàn thành thì kết thúc "chưa đạt".
    /// </summary>
    public static bool NothingLeft(IReadOnlyCollection<ActivityFacts> activities, ISet<int> settled) => CourseCompleted(activities, settled);

    /// <summary>Hạn của ghi danh tự đăng ký: Self-paced = hôm nay + thời hạn mặc định của phiên bản; Blended = ngày kết thúc lớp.</summary>
    public static DateOnly? SelfDueDate(DateOnly today, int? defaultCompletionDays, DateOnly? classEndDate) =>
        classEndDate ?? (defaultCompletionDays is { } d ? today.AddDays(d) : null);
}

/// <summary>Đối tượng của dòng mở đăng ký (FR03-05) xét cho một nhân viên.</summary>
public record OpenTarget(string TargetType, int? TargetId);

public static class RegistrationRules
{
    /// <summary>
    /// Nhân viên thuộc đối tượng mở đăng ký: toàn công ty; phòng ban của mình hoặc phòng ban cấp trên
    /// (mở cho phòng ban gồm cả phòng ban con — nhất quán với giao học); đúng chức danh.
    /// </summary>
    public static bool Matches(OpenTarget t, ISet<int> departmentWithAncestors, int? positionId) => t.TargetType switch
    {
        TargetTypes.All_ => true,
        TargetTypes.Department => t.TargetId is { } d && departmentWithAncestors.Contains(d),
        TargetTypes.Position => t.TargetId is { } p && p == positionId,
        _ => false,
    };

    /// <summary>Phòng ban và mọi cấp trên của nó. <paramref name="parentOf"/>: DepartmentId → ParentId.</summary>
    public static HashSet<int> WithAncestors(IReadOnlyDictionary<int, int?> parentOf, int departmentId)
    {
        var result = new HashSet<int>();
        int? current = departmentId;
        while (current is { } c && result.Add(c)) current = parentOf.GetValueOrDefault(c);
        return result;
    }
}
