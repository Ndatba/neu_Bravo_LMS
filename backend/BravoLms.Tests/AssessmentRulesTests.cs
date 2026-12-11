using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>
/// Bộ test chấm điểm với đáp án kỳ vọng (NFR-D05, FR04-11, PL-01 → PL-05) và quy tắc bài tập (Sprint 8).
/// </summary>
public class AssessmentRulesTests
{
    private static GradingQuestion Q(int id, string type, params (string Key, bool Correct)[] options) =>
        new(id, type, options.Select(o => new QuestionOption(o.Key, $"Phương án {o.Key}", o.Correct)).ToList());

    // Đề mẫu 4 câu: 2 một đáp án, 1 Đúng/Sai, 1 nhiều đáp án (A, C đúng)
    private static readonly GradingQuestion[] Exam =
    {
        Q(1, QuestionTypes.Single, ("A", true), ("B", false), ("C", false)),
        Q(2, QuestionTypes.Single, ("A", false), ("B", true)),
        Q(3, QuestionTypes.TrueFalse, ("A", false), ("B", true)),
        Q(4, QuestionTypes.Multiple, ("A", true), ("B", false), ("C", true), ("D", false)),
    };

    private static AttemptAnswer A(int id, params string[] selected) => new(id, null, selected);

    public static IEnumerable<object[]> ExpectedScores() => new[]
    {
        new object[] { new[] { A(1, "A"), A(2, "B"), A(3, "B"), A(4, "A", "C") }, 100m, 4 },
        new object[] { new[] { A(1, "A"), A(2, "B"), A(3, "B"), A(4, "A") }, 75m, 3 },            // thiếu một đáp án → sai
        new object[] { new[] { A(1, "A"), A(2, "B"), A(3, "B"), A(4, "A", "B", "C") }, 75m, 3 },  // chọn thừa → sai
        new object[] { new[] { A(1, "B"), A(2, "A") }, 0m, 0 },                                    // sai và bỏ trống
        new object[] { new[] { A(1, "a"), A(3, " B ") }, 50m, 2 },                                 // không phân biệt hoa thường
        new object[] { Array.Empty<AttemptAnswer>(), 0m, 0 },
        new object[] { new[] { A(1, "A"), A(99, "A") }, 25m, 1 },                                  // câu ngoài đề bị bỏ qua
    };

    [Theory]
    [MemberData(nameof(ExpectedScores))]
    public void Grades_with_expected_answer_key(AttemptAnswer[] answers, decimal expectedScore, int expectedCorrect)
    {
        var r = AssessmentRules.Grade(Exam, answers);
        r.Score.Should().Be(expectedScore);
        r.CorrectCount.Should().Be(expectedCorrect);
        r.Total.Should().Be(4);
    }

    [Fact]
    public void Score_is_rounded_to_two_decimals()
    {
        var three = Exam.Take(3).ToArray();
        AssessmentRules.Grade(three, [A(1, "A")]).Score.Should().Be(33.33m);
        AssessmentRules.Grade(three, [A(1, "A"), A(2, "B")]).Score.Should().Be(66.67m);
        AssessmentRules.Grade([], []).Score.Should().Be(0m);
    }

    [Fact]
    public void Pass_uses_score_at_least_pass_score()
    {
        AssessmentRules.Passed(80, 80).Should().BeTrue();
        AssessmentRules.Passed(79.99m, 80).Should().BeFalse();
        AssessmentRules.Passed(null, 80).Should().BeFalse();
    }

    [Fact]
    public void Deadline_and_overdue_use_server_time_with_grace()
    {
        var start = new DateTime(2027, 1, 1, 8, 0, 0, DateTimeKind.Utc);
        AssessmentRules.Deadline(start, 15).Should().Be(start.AddMinutes(15));
        AssessmentRules.Deadline(start, null).Should().BeNull();
        AssessmentRules.IsOverdue(start.AddMinutes(15).AddSeconds(20), start, 15).Should().BeFalse();
        AssessmentRules.IsOverdue(start.AddMinutes(15).AddSeconds(31), start, 15).Should().BeTrue();
        AssessmentRules.IsOverdue(start.AddDays(3), start, null).Should().BeFalse();
    }

    [Fact]
    public void Start_is_blocked_by_open_attempt_or_attempt_limit()
    {
        AssessmentRules.StartBlock(0, 3, hasOpenAttempt: true).Should().NotBeNull();
        AssessmentRules.StartBlock(3, 3, false).Should().Contain("3 lần");
        AssessmentRules.StartBlock(2, 3, false).Should().BeNull();
        AssessmentRules.StartBlock(50, null, false).Should().BeNull();
    }

    [Fact]
    public void Correct_answers_are_shown_only_after_pass_or_last_attempt()
    {
        AssessmentRules.ShowCorrectAnswers(60, 80, 1, 3).Should().BeFalse();
        AssessmentRules.ShowCorrectAnswers(80, 80, 1, 3).Should().BeTrue();
        AssessmentRules.ShowCorrectAnswers(60, 80, 3, 3).Should().BeTrue();
        AssessmentRules.ShowCorrectAnswers(60, 80, 10, null).Should().BeFalse();
    }

    [Fact]
    public void Shuffle_keeps_every_question_and_option()
    {
        var order = AssessmentRules.Shuffle(Exam, new Random(7));
        order.Select(o => o.QuestionId).Should().BeEquivalentTo(new[] { 1, 2, 3, 4 });
        order.Single(o => o.QuestionId == 4).Options.Should().BeEquivalentTo(new[] { "A", "B", "C", "D" });
        order.Single(o => o.QuestionId == 3).Options.Should().Equal("A", "B"); // Đúng/Sai giữ thứ tự
        order.Should().OnlyContain(o => o.Selected.Length == 0);
    }

    [Fact]
    public void Merge_keeps_order_and_sanitizes_selection()
    {
        var map = Exam.ToDictionary(q => q.QuestionId);
        var current = AssessmentRules.Shuffle(Exam, new Random(1));
        var merged = AssessmentRules.Merge(current, [A(1, "B", "C"), A(4, "c", "a", "Z"), A(99, "A")], map);
        merged.Select(m => m.QuestionId).Should().Equal(current.Select(c => c.QuestionId));
        merged.Single(m => m.QuestionId == 1).Selected.Should().Equal("B");       // một đáp án → giữ một
        merged.Single(m => m.QuestionId == 4).Selected.Should().Equal("C", "A");  // bỏ phương án lạ
        merged.Single(m => m.QuestionId == 2).Selected.Should().BeEmpty();
    }

    [Fact]
    public void Answers_json_is_compatible_with_seed_format()
    {
        var parsed = AssessmentRules.ParseAnswers("""[{"questionId":5,"selected":["A"]}]""");
        parsed.Should().ContainSingle(a => a.QuestionId == 5 && a.Selected.Single() == "A" && a.Options == null);
        AssessmentRules.ParseAnswers(null).Should().BeEmpty();
        AssessmentRules.ParseAnswers(AssessmentRules.AnswersToJson(parsed)).Should().BeEquivalentTo(parsed);
    }

    [Fact]
    public void Assignment_due_late_resubmit_and_completion()
    {
        var enrolled = new DateOnly(2027, 1, 1);
        AssessmentRules.AssignmentDue(7, null, enrolled).Should().Be(new DateOnly(2027, 1, 8));
        AssessmentRules.AssignmentDue(7, new DateOnly(2027, 2, 1), enrolled).Should().Be(new DateOnly(2027, 2, 8));
        AssessmentRules.AssignmentDue(null, null, enrolled).Should().BeNull();
        AssessmentRules.IsLate(new DateOnly(2027, 1, 9), new DateOnly(2027, 1, 8)).Should().BeTrue();
        AssessmentRules.IsLate(new DateOnly(2027, 1, 8), new DateOnly(2027, 1, 8)).Should().BeFalse();
        AssessmentRules.SubmitBlock(1, allowResubmit: false).Should().NotBeNull();
        AssessmentRules.SubmitBlock(0, false).Should().BeNull();
        AssessmentRules.AssignmentCompleted([50, 75], 70).Should().BeTrue();
        AssessmentRules.AssignmentCompleted([50, null], 70).Should().BeFalse();
    }
}
