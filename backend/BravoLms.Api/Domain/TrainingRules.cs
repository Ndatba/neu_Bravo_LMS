using System.Text.RegularExpressions;

namespace BravoLms.Api.Domain;

/// <summary>Một khóa trong chương trình như người dùng gửi lên — thứ tự trong danh sách là thứ tự gợi ý.</summary>
public record PathCourseItem(int CourseId, bool IsRequired = true, int? PrerequisiteCourseId = null, bool AcceptPriorResult = true);

/// <summary>Thông tin một khóa để xét chương trình có triển khai được không.</summary>
public record PathCourseFacts(string Code, string CourseStatus, bool HasPublishedVersion, bool IsRequired);

/// <summary>Quy tắc chương trình đào tạo (FR03-01). Hàm thuần, có test đơn vị.</summary>
public static partial class PathRules
{
    /// <summary>Mã chương trình/lớp: chữ in hoa, số, dấu chấm, gạch ngang, gạch dưới (cột VARCHAR, không dấu).</summary>
    public static bool IsValidCode(string code) => CodePattern().IsMatch(code);

    [GeneratedRegex("^[A-Z0-9][A-Z0-9._-]{0,29}$")]
    private static partial Regex CodePattern();

    /// <summary>
    /// Kiểm tra danh sách khóa: không trùng; khóa tiên quyết phải thuộc chương trình và đứng <b>trước</b> khóa cần nó
    /// (vì vậy không thể có vòng lặp). Trả lỗi đầu tiên hoặc null.
    /// </summary>
    public static string? ValidateCourses(IReadOnlyList<PathCourseItem> items, IReadOnlyDictionary<int, string>? codes = null)
    {
        string Name(int id) => codes is not null && codes.TryGetValue(id, out var c) ? c : $"#{id}";
        var seen = new HashSet<int>();
        foreach (var item in items)
        {
            if (!seen.Add(item.CourseId)) return $"Khóa {Name(item.CourseId)} xuất hiện hai lần trong chương trình.";
            if (item.PrerequisiteCourseId is not { } pre) continue;
            if (pre == item.CourseId) return $"Khóa {Name(item.CourseId)} không thể là tiên quyết của chính nó.";
            if (!items.Any(x => x.CourseId == pre))
                return $"Khóa tiên quyết của {Name(item.CourseId)} phải thuộc chương trình.";
            if (!seen.Contains(pre))
                return $"Khóa tiên quyết {Name(pre)} phải đứng trước khóa {Name(item.CourseId)}.";
        }
        return null;
    }

    /// <summary>Điều kiện kích hoạt (chỉ chương trình ACTIVE mới được giao — BR-01): mọi khóa đang công bố và đã có bản xuất bản.</summary>
    public static List<string> ActivationIssues(IReadOnlyList<PathCourseFacts> courses)
    {
        var issues = new List<string>();
        if (courses.Count == 0)
        {
            issues.Add("Chương trình chưa có khóa đào tạo nào.");
            return issues;
        }
        if (!courses.Any(c => c.IsRequired)) issues.Add("Chương trình cần ít nhất một khóa bắt buộc.");
        foreach (var c in courses)
        {
            if (c.CourseStatus != CourseStatus.Active) issues.Add($"Khóa {c.Code} đã ngừng hoạt động.");
            else if (!c.HasPublishedVersion) issues.Add($"Khóa {c.Code} chưa có phiên bản xuất bản.");
        }
        return issues;
    }
}

/// <summary>Một buổi học để xét trùng lịch.</summary>
public record SessionSlot(int SessionId, int InstructorId, DateTime StartUtc, DateTime EndUtc);

/// <summary>Quy tắc lớp Blended và buổi học (FR03-03, FR03-04, FR03-11). Hàm thuần, có test đơn vị.</summary>
public static class ClassRules
{
    /// <summary>Giờ Việt Nam (không có giờ mùa hè) — ngày của lớp so theo giờ địa phương.</summary>
    public static readonly TimeSpan LocalOffset = TimeSpan.FromHours(7);

    public static DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(utc + LocalOffset);

    public static DateOnly Today(DateTime utcNow) => LocalDate(utcNow);

    /// <summary>Lớp còn hoạt động: sửa được, lập lịch được, nhận ghi danh.</summary>
    public static readonly string[] OpenStatuses = { ClassStatus.Draft, ClassStatus.Scheduled, ClassStatus.InProgress };

    public static bool IsOpen(string status) => OpenStatuses.Contains(status);

    public static string? ValidateDates(DateOnly start, DateOnly end) =>
        end < start ? "Ngày kết thúc lớp phải từ ngày bắt đầu trở đi." : null;

    /// <summary>Buổi học: kết thúc sau bắt đầu, trong cùng một ngày, nằm trong khoảng thời gian lớp (AT-05).</summary>
    public static string? ValidateSessionTime(DateOnly classStart, DateOnly classEnd, DateTime startUtc, DateTime endUtc)
    {
        if (endUtc <= startUtc) return "Giờ kết thúc buổi học phải sau giờ bắt đầu.";
        var day = LocalDate(startUtc);
        if (LocalDate(endUtc) != day) return "Buổi học phải bắt đầu và kết thúc trong cùng một ngày.";
        if (day < classStart || day > classEnd)
            return $"Buổi học phải nằm trong thời gian lớp ({classStart:dd/MM/yyyy} – {classEnd:dd/MM/yyyy}).";
        return null;
    }

    public static bool Overlaps(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd) => aStart < bEnd && bStart < aEnd;

    /// <summary>Buổi khác (không tính chính nó) trùng giờ với khung thời gian cho trước.</summary>
    public static SessionSlot? FirstOverlap(IEnumerable<SessionSlot> others, int? selfId, DateTime startUtc, DateTime endUtc) =>
        others.FirstOrDefault(s => s.SessionId != selfId && Overlaps(s.StartUtc, s.EndUtc, startUtc, endUtc));

    /// <summary>
    /// Trạng thái theo lịch: lớp Nháp/Đã lập lịch tự chuyển qua lại — <c>SCHEDULED</c> khi có ít nhất một buổi
    /// và mọi hoạt động SESSION bắt buộc đều đã có buổi (chưa hủy); các trạng thái khác giữ nguyên.
    /// </summary>
    public static string ScheduleStatus(string current, IEnumerable<int> requiredSessionActivityIds, IEnumerable<int> scheduledActivityIds)
    {
        if (current is not (ClassStatus.Draft or ClassStatus.Scheduled)) return current;
        var scheduled = scheduledActivityIds.ToHashSet();
        return scheduled.Count > 0 && requiredSessionActivityIds.All(scheduled.Contains) ? ClassStatus.Scheduled : ClassStatus.Draft;
    }

    /// <summary>Lớp đã lập lịch tự chuyển "Đang diễn ra" khi tới ngày bắt đầu.</summary>
    public static bool ShouldStart(string status, DateOnly startDate, DateOnly today) =>
        status == ClassStatus.Scheduled && startDate <= today;

    /// <summary>Kết thúc lớp: lớp đang diễn ra, hoặc đã lập lịch mà đã tới ngày bắt đầu.</summary>
    public static bool CanComplete(string status, DateOnly startDate, DateOnly today) =>
        status == ClassStatus.InProgress || (status == ClassStatus.Scheduled && startDate <= today);
}
