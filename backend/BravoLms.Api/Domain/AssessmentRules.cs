using System.Text.Json;
using System.Text.Json.Serialization;

namespace BravoLms.Api.Domain;

/// <summary>
/// Một câu trong lần làm (lưu ở <c>QuizAttempts.AnswersJson</c>): thứ tự câu và phương án đã xáo (PL-03) cùng lựa chọn.
/// Dạng tương thích dữ liệu cũ <c>[{"questionId":12,"selected":["A"]}]</c>.
/// </summary>
public record AttemptAnswer(
    [property: JsonPropertyName("questionId")] int QuestionId,
    [property: JsonPropertyName("options")] string[]? Options,
    [property: JsonPropertyName("selected")] string[] Selected);

/// <summary>Câu hỏi và đáp án để chấm.</summary>
public record GradingQuestion(int QuestionId, string QuestionType, IReadOnlyList<QuestionOption> Options)
{
    public HashSet<string> CorrectKeys => Options.Where(o => o.IsCorrect).Select(o => o.Key).ToHashSet();
}

public record GradeResult(decimal Score, int CorrectCount, int Total, IReadOnlyDictionary<int, bool> Correct);

/// <summary>Quy tắc bài kiểm tra (FR04-10, FR04-11, PL-01 → PL-05) và bài tập (FR04-12). Hàm thuần, có test đơn vị.</summary>
public static class AssessmentRules
{
    /// <summary>Thời gian chờ sau hạn để nhận lần nộp đang gửi (trễ mạng); quá mức này lần làm bị đóng tự động.</summary>
    public static readonly TimeSpan SubmitGrace = TimeSpan.FromSeconds(30);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static List<AttemptAnswer> ParseAnswers(string? json) =>
        string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<AttemptAnswer>>(json, Json) ?? [];

    public static string AnswersToJson(IEnumerable<AttemptAnswer> answers) => JsonSerializer.Serialize(answers, Json);

    /// <summary>
    /// Câu đúng khi tập phương án chọn <b>trùng khớp</b> tập đáp án đúng (câu nhiều đáp án phải chọn đủ và đúng, PL-05).
    /// </summary>
    public static bool IsCorrect(GradingQuestion q, IEnumerable<string>? selected)
    {
        var chosen = (selected ?? []).Select(s => s.Trim().ToUpperInvariant()).ToHashSet();
        return chosen.Count > 0 && chosen.SetEquals(q.CorrectKeys);
    }

    /// <summary>
    /// Điểm = số câu đúng / tổng số câu × 100, làm tròn 2 chữ số (PL-04, PL-05). Câu không trả lời tính sai;
    /// câu trả lời không thuộc đề bị bỏ qua. Đề không có câu nào → 0.
    /// </summary>
    public static GradeResult Grade(IReadOnlyCollection<GradingQuestion> questions, IEnumerable<AttemptAnswer> answers)
    {
        var byId = answers.GroupBy(a => a.QuestionId).ToDictionary(g => g.Key, g => g.Last().Selected);
        var correct = questions.ToDictionary(q => q.QuestionId, q => IsCorrect(q, byId.GetValueOrDefault(q.QuestionId)));
        var count = correct.Values.Count(c => c);
        var score = questions.Count == 0 ? 0m : Math.Round(count * 100m / questions.Count, 2, MidpointRounding.AwayFromZero);
        return new GradeResult(score, count, questions.Count, correct);
    }

    public static bool Passed(decimal? score, decimal? passScore) => score is { } s && s >= (passScore ?? 0);

    /// <summary>Hạn nộp = bắt đầu + thời gian làm (giờ máy chủ); không giới hạn thời gian → null.</summary>
    public static DateTime? Deadline(DateTime startedAt, int? timeLimitMinutes) =>
        timeLimitMinutes is > 0 ? startedAt.AddMinutes(timeLimitMinutes.Value) : null;

    /// <summary>Đã quá hạn kể cả thời gian chờ — không nhận câu trả lời nữa, lần làm được đóng và chấm theo câu đã lưu.</summary>
    public static bool IsOverdue(DateTime now, DateTime startedAt, int? timeLimitMinutes) =>
        Deadline(startedAt, timeLimitMinutes) is { } d && now > d + SubmitGrace;

    /// <summary>
    /// Lý do không được bắt đầu lần làm mới, hoặc null: còn lần đang làm; đã dùng hết số lần (NULL = không giới hạn).
    /// Đã đạt vẫn được làm tiếp nếu còn lượt (PL-01 lấy điểm cao nhất).
    /// </summary>
    public static string? StartBlock(int attemptsUsed, int? maxAttempts, bool hasOpenAttempt)
    {
        if (hasOpenAttempt) return "Bạn đang có một lần làm chưa nộp.";
        if (maxAttempts is { } max && attemptsUsed >= max) return $"Bạn đã dùng hết {max} lần làm.";
        return null;
    }

    /// <summary>
    /// Đã dùng hết số lần làm mà điểm cao nhất vẫn chưa đạt: điểm cao nhất (PL-01) là kết quả cuối của bài kiểm tra.
    /// Không công nhận là đạt, nhưng người học được đi tiếp phần sau thay vì mắc kẹt ở bài này.
    /// </summary>
    public static bool Exhausted(int attemptsUsed, int? maxAttempts, bool hasOpenAttempt, decimal? bestScore, decimal? passScore) =>
        maxAttempts is { } max && attemptsUsed >= max && !hasOpenAttempt && !Passed(bestScore, passScore);

    /// <summary>PL-02: đáp án đúng chỉ hiện khi đã Đạt hoặc đã dùng hết số lần làm.</summary>
    public static bool ShowCorrectAnswers(decimal? bestScore, decimal? passScore, int attemptsUsed, int? maxAttempts) =>
        Passed(bestScore, passScore) || (maxAttempts is { } max && attemptsUsed >= max);

    /// <summary>
    /// Xáo câu và phương án cho một lần làm (PL-03). Câu Đúng/Sai giữ thứ tự phương án.
    /// </summary>
    public static List<AttemptAnswer> Shuffle(IEnumerable<GradingQuestion> questions, Random random)
    {
        var list = questions.Select(q =>
        {
            var keys = q.Options.Select(o => o.Key).ToArray();
            if (q.QuestionType != QuestionTypes.TrueFalse) random.Shuffle(keys);
            return new AttemptAnswer(q.QuestionId, keys, []);
        }).ToArray();
        random.Shuffle(list);
        return list.ToList();
    }

    /// <summary>
    /// Giữ thứ tự đã xáo, chỉ thay lựa chọn của các câu thuộc đề; phương án không có trong câu bị loại bỏ.
    /// Câu một đáp án chỉ giữ một lựa chọn.
    /// </summary>
    public static List<AttemptAnswer> Merge(IReadOnlyList<AttemptAnswer> current, IEnumerable<AttemptAnswer> incoming,
        IReadOnlyDictionary<int, GradingQuestion> questions)
    {
        var updates = incoming.GroupBy(a => a.QuestionId).ToDictionary(g => g.Key, g => g.Last().Selected ?? []);
        return current.Select(a =>
        {
            if (!updates.TryGetValue(a.QuestionId, out var sel) || !questions.TryGetValue(a.QuestionId, out var q)) return a;
            var valid = q.Options.Select(o => o.Key).ToHashSet();
            var chosen = sel.Select(s => s.Trim().ToUpperInvariant()).Where(valid.Contains).Distinct().ToArray();
            if (q.QuestionType != QuestionTypes.Multiple && chosen.Length > 1) chosen = chosen[..1];
            return a with { Selected = chosen };
        }).ToList();
    }

    /// <summary>Hạn nộp bài tập: ngày bắt đầu lớp (Blended) hoặc ngày ghi danh (Self-paced) + <c>DueOffsetDays</c>.</summary>
    public static DateOnly? AssignmentDue(int? dueOffsetDays, DateOnly? classStart, DateOnly enrolledOn) =>
        dueOffsetDays is { } d ? (classStart ?? enrolledOn).AddDays(d) : null;

    /// <summary>Nộp muộn khi ngày nộp (giờ VN) sau hạn.</summary>
    public static bool IsLate(DateOnly submittedOn, DateOnly? due) => due is { } d && submittedOn > d;

    /// <summary>Nộp lần sau chỉ khi cho phép nộp lại (đặc tả 3.25).</summary>
    public static string? SubmitBlock(int previousCount, bool allowResubmit) =>
        previousCount > 0 && !allowResubmit ? "Bài tập này không cho nộp lại." : null;

    /// <summary>Hoạt động bài tập hoàn thành khi có bài đã chấm đạt điểm yêu cầu (đặc tả 3.23).</summary>
    public static bool AssignmentCompleted(IEnumerable<decimal?> gradedScores, decimal? passScore) =>
        gradedScores.Any(s => Passed(s, passScore));
}
