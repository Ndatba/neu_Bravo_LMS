namespace BravoLms.Api.Domain;

/// <summary>
/// Quy tắc thống nhất cho báo cáo (BR-14, NFR-D05, mục 3.4 đặc tả yêu cầu — KPI-01 → KPI-06). Hàm thuần, có test đơn vị.
/// <list type="bullet">
/// <item>Đơn vị đếm là <b>lượt ghi danh</b>; ghi danh hợp lệ = không ở trạng thái Rút học/Hủy. Một ghi danh dùng chung cho
/// nhiều chương trình chỉ là một dòng Enrollments nên chỉ được đếm một lần (AT-15).</item>
/// <item>Kỳ báo cáo lọc theo <b>ngày ghi danh</b> (giờ VN) với báo cáo ghi danh, theo <b>ngày giao</b> với chương trình,
/// theo <b>giờ bắt đầu buổi</b> với tham dự; hai đầu kỳ đều tính trọn ngày.</item>
/// <item>Tỷ lệ = tử số / mẫu số × 100, làm tròn 1 chữ số; mẫu số 0 → không có tỷ lệ (null), không hiển thị 0%.</item>
/// </list>
/// </summary>
public static class ReportRules
{
    /// <summary>Tối đa số dòng một lần xuất XLSX (NFR-P02 thử với 10.000 dòng).</summary>
    public const int MaxExportRows = 50_000;

    /// <summary>Tối đa số dòng một bản in PDF; nhiều hơn thì dùng Excel hoặc thu hẹp bộ lọc.</summary>
    public const int MaxPrintRows = 2_000;

    public static bool IsValid(string status) =>
        status is not (EnrollmentStatus.Withdrawn or EnrollmentStatus.Cancelled);

    /// <summary>Quá hạn (cờ tính toán): ghi danh đang hiệu lực có hạn trước hôm nay (giờ VN) — khớp <c>vw_EnrollmentStatus.IsOverdue</c>.</summary>
    public static bool IsOverdue(string status, DateOnly? dueDate, DateOnly today) =>
        EnrollmentRules.IsActive(status) && dueDate is { } d && d < today;

    /// <summary>Tỷ lệ phần trăm làm tròn 1 chữ số; mẫu số 0 → null.</summary>
    public static decimal? Rate(int numerator, int denominator) =>
        denominator <= 0 ? null : Math.Round(numerator * 100m / denominator, 1, MidpointRounding.AwayFromZero);

    /// <summary>Kỳ báo cáo (ngày giờ VN, hai đầu tính trọn ngày) → mốc UTC [from, to). Đầu kỳ sau cuối kỳ → lỗi.</summary>
    public static (DateTime? FromUtc, DateTime? ToUtc) Period(DateOnly? from, DateOnly? to)
    {
        if (from is { } f && to is { } t && f > t) throw new ArgumentException("Ngày bắt đầu kỳ phải trước hoặc bằng ngày kết thúc.");
        return (from?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) - ClassRules.LocalOffset,
                to?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) - ClassRules.LocalOffset);
    }

    public static bool InPeriod(DateTime utc, DateTime? fromUtc, DateTime? toUtc) =>
        (fromUtc is null || utc >= fromUtc) && (toUtc is null || utc < toUtc);

    /// <summary>
    /// Lượt giao chương trình hoàn thành (FR04-20, KPI-06): có ít nhất một khóa bắt buộc và mọi khóa bắt buộc đã Đạt
    /// (kể cả công nhận từ ghi danh khác — BR-16).
    /// </summary>
    public static bool PathCompleted(int requiredCount, int passedRequired) =>
        requiredCount > 0 && passedRequired >= requiredCount;

    /// <summary>Lượt giao chương trình quá hạn: chưa hoàn thành và hạn của lượt giao đã qua (FR06-03, mục 4.5).</summary>
    public static bool PathOverdue(bool completed, DateOnly? dueDate, DateOnly today) =>
        !completed && dueDate is { } d && d < today;

    /// <summary>Tham dự đáp ứng quy định (KPI-05): Có mặt hoặc Đi muộn. Vắng có phép không tính là tham dự.</summary>
    public static bool Attended(string? attendanceStatus) =>
        attendanceStatus is AttendanceStatus.Present or AttendanceStatus.Late;

    /// <summary>Nhãn nguồn ghi danh dùng chung cho danh sách ghi danh, hồ sơ và báo cáo.</summary>
    public static string SourceLabel(bool hasAssignment, string? pathCode, bool isClassAssignment) =>
        !hasAssignment ? "Tự đăng ký" : pathCode is { } code ? $"Chương trình {code}" : isClassAssignment ? "Giao lớp" : "Giao khóa";

    public static string StatusLabel(string status) => status switch
    {
        EnrollmentStatus.NotStarted => "Chưa bắt đầu",
        EnrollmentStatus.InProgress => "Đang học",
        EnrollmentStatus.Completed => "Hoàn thành",
        EnrollmentStatus.Closed => "Đã chốt, chưa đạt",
        EnrollmentStatus.Withdrawn => "Rút học",
        EnrollmentStatus.Cancelled => "Đã hủy",
        _ => status,
    };

    public static string? ResultLabel(string? result) => result switch
    {
        EnrollmentResults.Passed => "Đạt",
        EnrollmentResults.Failed => "Không đạt",
        _ => null,
    };

    public static string ClassStatusLabel(string status) => status switch
    {
        ClassStatus.Draft => "Nháp, chưa đủ lịch",
        ClassStatus.Scheduled => "Đã lập lịch",
        ClassStatus.InProgress => "Đang diễn ra",
        ClassStatus.Completed => "Đã kết thúc",
        ClassStatus.Cancelled => "Đã hủy",
        _ => status,
    };

    public static string ModeLabel(string mode) => mode == DeliveryModes.Blended ? "Học kết hợp" : "Tự học trực tuyến";
}
