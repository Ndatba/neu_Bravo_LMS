namespace BravoLms.Api.Domain;

/// <summary>Một buổi học của hoạt động SESSION cùng kết quả tham dự (nếu có) của một học viên.</summary>
public record SessionAttendanceFact(string SessionStatus, string? AttendanceStatus);

/// <summary>
/// Quy tắc học Blended (S9, AD05): điểm danh (FR04-15, BR-08), xét hoàn thành hoạt động buổi học, lịch học (FR04-06),
/// chốt kết quả lớp (FR04-19) và nhắc hạn. Hàm thuần, có test đơn vị.
/// </summary>
public static class BlendedRules
{
    /// <summary>Điểm danh mở từ 30 phút trước giờ bắt đầu buổi (GV mở danh sách khi học viên tới lớp).</summary>
    public static readonly TimeSpan AttendanceOpensBefore = TimeSpan.FromMinutes(30);

    /// <summary>Lịch học xem tối đa 62 ngày một lần (đủ một tháng kèm các ngày đầu/cuối của lưới lịch).</summary>
    public const int MaxScheduleDays = 62;

    /// <summary>Nhắc hạn hoàn thành khóa trong vòng 3 ngày trước hạn; nhắc buổi học trong 24 giờ trước giờ bắt đầu.</summary>
    public const int DueReminderDays = 3;
    public static readonly TimeSpan SessionReminderAhead = TimeSpan.FromHours(24);

    public static bool IsAttended(string? attendanceStatus) =>
        attendanceStatus is AttendanceStatus.Present or AttendanceStatus.Late;

    /// <summary>Lý do chưa điểm danh được buổi học, hoặc null nếu được.</summary>
    public static string? AttendanceBlock(string sessionStatus, string classStatus, DateTime sessionStartUtc, DateTime nowUtc)
    {
        if (sessionStatus == SessionStatus.Cancelled) return "Buổi học đã bị hủy, không điểm danh.";
        if (classStatus is ClassStatus.Cancelled or ClassStatus.Draft) return "Lớp chưa lập lịch hoặc đã hủy, không điểm danh.";
        if (nowUtc < sessionStartUtc - AttendanceOpensBefore)
            return "Chưa tới giờ buổi học; điểm danh mở từ 30 phút trước giờ bắt đầu.";
        return null;
    }

    /// <summary>
    /// Hoạt động buổi học hoàn thành (đặc tả CSDL 3.23): nếu <c>RequireAttendance</c> — có mặt hoặc đi muộn ở ít nhất một buổi
    /// chưa hủy của hoạt động (buổi chính hoặc buổi bù); nếu không yêu cầu điểm danh — khi một buổi của hoạt động đã diễn ra.
    /// Vắng có phép không tính là tham dự.
    /// </summary>
    public static bool SessionActivityCompleted(bool requireAttendance, IEnumerable<SessionAttendanceFact> sessions)
    {
        var live = sessions.Where(s => s.SessionStatus != SessionStatus.Cancelled).ToList();
        return requireAttendance
            ? live.Any(s => IsAttended(s.AttendanceStatus))
            : live.Any(s => s.SessionStatus == SessionStatus.Done);
    }

    /// <summary>Khoảng ngày xem lịch (giờ VN) hợp lệ; trả lỗi hoặc null.</summary>
    public static string? ValidateRange(DateOnly from, DateOnly to)
    {
        if (to < from) return "Ngày kết thúc phải từ ngày bắt đầu trở đi.";
        if (to.DayNumber - from.DayNumber + 1 > MaxScheduleDays) return $"Chỉ xem tối đa {MaxScheduleDays} ngày một lần.";
        return null;
    }

    /// <summary>Mốc UTC [đầu ngày <paramref name="from"/>, đầu ngày sau <paramref name="to"/>) theo giờ Việt Nam.</summary>
    public static (DateTime FromUtc, DateTime ToUtc) UtcBounds(DateOnly from, DateOnly to) =>
        (from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) - ClassRules.LocalOffset,
         to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) - ClassRules.LocalOffset);

    /// <summary>Ghi danh đang hiệu lực có hạn trong vòng <see cref="DueReminderDays"/> ngày tới (kể cả hôm nay) thì nhắc.</summary>
    public static bool ShouldRemindDue(DateOnly? dueDate, DateOnly today) =>
        dueDate is { } d && d >= today && d.DayNumber - today.DayNumber <= DueReminderDays;

    /// <summary>
    /// Chốt kết quả lớp (FR04-19): chỉ khi lớp đã kết thúc, chưa chốt; còn bài nộp chờ chấm thì chặn (AD05-A4 — không coi bài chưa
    /// chấm là đạt hay trượt). Trả danh sách lý do chặn.
    /// </summary>
    public static List<string> FinalizeIssues(string classStatus, bool alreadyFinalized, int pendingSubmissions)
    {
        var issues = new List<string>();
        if (alreadyFinalized) issues.Add("Lớp đã được chốt kết quả.");
        else if (classStatus != ClassStatus.Completed) issues.Add("Kết thúc lớp trước khi chốt kết quả.");
        if (pendingSubmissions > 0) issues.Add($"Còn {pendingSubmissions} bài nộp chờ chấm; chấm xong rồi mới chốt.");
        return issues;
    }
}
