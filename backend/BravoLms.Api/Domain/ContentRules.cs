using System.Text.Json;
using System.Text.Json.Serialization;

namespace BravoLms.Api.Domain;

// Quy tắc nội dung khóa đào tạo dùng ở Sprint 3 (FR02-07, FR04-08, FR04-09).
// Viết dạng hàm thuần để kiểm thử đơn vị, không phụ thuộc CSDL.

/// <summary>Một phương án trả lời trong OptionsJson: [{"key":"A","text":"…","isCorrect":true}].</summary>
public record QuestionOption(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("isCorrect")] bool IsCorrect);

public static class QuestionRules
{
    public const int MaxOptions = 8;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// SINGLE: 2–8 phương án, đúng một đáp án. MULTIPLE: 2–8 phương án, ít nhất một đáp án.
    /// TRUE_FALSE: đúng 2 phương án (Đúng/Sai), một đáp án. Trả null nếu hợp lệ.
    /// </summary>
    public static string? Validate(string type, string content, IReadOnlyList<QuestionOption> options)
    {
        if (!QuestionTypes.All.Contains(type)) return "Loại câu hỏi không hợp lệ.";
        if (string.IsNullOrWhiteSpace(content)) return "Nội dung câu hỏi không được để trống.";
        if (options.Any(o => string.IsNullOrWhiteSpace(o.Text))) return "Phương án trả lời không được để trống.";
        if (options.Select(o => o.Text.Trim().ToLowerInvariant()).Distinct().Count() != options.Count)
            return "Các phương án trả lời không được trùng nhau.";
        var correct = options.Count(o => o.IsCorrect);
        return type switch
        {
            QuestionTypes.TrueFalse when options.Count != 2 => "Câu Đúng/Sai có đúng 2 phương án.",
            _ when options.Count < 2 => "Câu hỏi cần ít nhất 2 phương án.",
            _ when options.Count > MaxOptions => $"Câu hỏi có tối đa {MaxOptions} phương án.",
            QuestionTypes.Multiple when correct < 1 => "Câu nhiều đáp án cần ít nhất một đáp án đúng.",
            QuestionTypes.Single or QuestionTypes.TrueFalse when correct != 1 => "Câu một đáp án cần đúng một đáp án đúng.",
            _ => null,
        };
    }

    /// <summary>Chuẩn hóa: cắt khoảng trắng, đặt lại khóa A, B, C… theo thứ tự.</summary>
    public static List<QuestionOption> Normalize(IEnumerable<QuestionOption> options) =>
        options.Select((o, i) => new QuestionOption(((char)('A' + i)).ToString(), o.Text.Trim(), o.IsCorrect)).ToList();

    public static string ToJson(IEnumerable<QuestionOption> options) => JsonSerializer.Serialize(options, Json);

    public static List<QuestionOption> FromJson(string json) =>
        JsonSerializer.Deserialize<List<QuestionOption>>(json, Json) ?? [];
}

/// <summary>Dữ liệu tối thiểu của một hoạt động để kiểm tra gửi duyệt.</summary>
public record ActivityCheck(int ActivityId, int ModuleId, string Title, string ActivityType, bool IsRequired,
    bool HasMaterial, int? VideoDurationSec, decimal? PassScore, string? Instructions, int QuestionCount, int InvalidQuestionCount);

public record ModuleCheck(int ModuleId, string Title);

/// <summary>Một lỗi cấu hình; ActivityId/ModuleId giúp giao diện chỉ tới đúng chỗ cần sửa.</summary>
public record ContentIssue(string Message, int? ModuleId = null, int? ActivityId = null);

public static class SubmitRules
{
    /// <summary>
    /// Bộ kiểm tra khi gửi duyệt và trước khi xuất bản (FR02-07, AD01-A2, FR04-09). Danh sách rỗng = hợp lệ.
    /// </summary>
    public static List<ContentIssue> Validate(string deliveryMode, decimal? estimatedHours, bool hasInstructor,
        IReadOnlyList<ModuleCheck> modules, IReadOnlyList<ActivityCheck> activities)
    {
        var issues = new List<ContentIssue>();
        if (!hasInstructor) issues.Add(new("Khóa đào tạo chưa có giảng viên phụ trách nội dung."));
        if (estimatedHours is null) issues.Add(new("Chưa khai báo thời lượng dự kiến của phiên bản."));
        if (modules.Count == 0)
        {
            issues.Add(new("Khóa đào tạo chưa có chương nào."));
            return issues;
        }
        foreach (var m in modules.Where(m => activities.All(a => a.ModuleId != m.ModuleId)))
            issues.Add(new($"Chương \"{m.Title}\" chưa có hoạt động.", m.ModuleId));

        if (activities.Count > 0 && !activities.Any(a => a.IsRequired))
            issues.Add(new("Cần ít nhất một hoạt động bắt buộc để xác định điều kiện hoàn thành."));

        var sessions = activities.Count(a => a.ActivityType == ActivityTypes.Session);
        if (deliveryMode == DeliveryModes.SelfPaced && sessions > 0)
            issues.Add(new("Khóa tự học trực tuyến không được có hoạt động buổi học."));
        if (deliveryMode == DeliveryModes.Blended)
        {
            if (sessions == 0) issues.Add(new("Khóa đào tạo kết hợp cần ít nhất một buổi học trực tiếp/trực tuyến."));
            if (activities.Count > 0 && activities.All(a => a.ActivityType == ActivityTypes.Session))
                issues.Add(new("Khóa đào tạo kết hợp cần có cả hoạt động tự học."));
        }

        foreach (var a in activities)
        {
            switch (a.ActivityType)
            {
                case ActivityTypes.Video:
                    if (!a.HasMaterial) issues.Add(new($"Video \"{a.Title}\" chưa có tệp.", a.ModuleId, a.ActivityId));
                    if (a.VideoDurationSec is null)
                        issues.Add(new($"Video \"{a.Title}\" chưa có thời lượng (cần để tính tỷ lệ xem).", a.ModuleId, a.ActivityId));
                    break;
                case ActivityTypes.Document when !a.HasMaterial:
                    issues.Add(new($"Tài liệu \"{a.Title}\" chưa có tệp.", a.ModuleId, a.ActivityId));
                    break;
                case ActivityTypes.Quiz:
                    if (a.QuestionCount == 0) issues.Add(new($"Bài kiểm tra \"{a.Title}\" chưa có câu hỏi.", a.ModuleId, a.ActivityId));
                    if (a.InvalidQuestionCount > 0)
                        issues.Add(new($"Bài kiểm tra \"{a.Title}\" có {a.InvalidQuestionCount} câu hỏi không hợp lệ.", a.ModuleId, a.ActivityId));
                    if (a.PassScore is null) issues.Add(new($"Bài kiểm tra \"{a.Title}\" chưa có điểm đạt.", a.ModuleId, a.ActivityId));
                    break;
                case ActivityTypes.Assignment:
                    if (string.IsNullOrWhiteSpace(a.Instructions) || a.PassScore is null)
                        issues.Add(new($"Bài tập \"{a.Title}\" thiếu hướng dẫn hoặc điểm đạt.", a.ModuleId, a.ActivityId));
                    break;
            }
        }
        return issues;
    }
}
