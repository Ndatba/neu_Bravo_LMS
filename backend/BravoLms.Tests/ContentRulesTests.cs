using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Kiểm thử đơn vị bộ kiểm tra câu hỏi (FR04-08) và bộ kiểm tra gửi duyệt (FR02-07, AD01-A2).</summary>
public class ContentRulesTests
{
    private static QuestionOption O(string text, bool correct = false) => new("", text, correct);

    [Theory(DisplayName = "Câu hỏi: số phương án và số đáp án đúng theo loại")]
    [InlineData("SINGLE", 2, 1, true)]
    [InlineData("SINGLE", 4, 2, false)]
    [InlineData("SINGLE", 3, 0, false)]
    [InlineData("MULTIPLE", 4, 3, true)]
    [InlineData("MULTIPLE", 4, 0, false)]
    [InlineData("MULTIPLE", 1, 1, false)]
    [InlineData("MULTIPLE", 9, 1, false)]
    [InlineData("TRUE_FALSE", 2, 1, true)]
    [InlineData("TRUE_FALSE", 3, 1, false)]
    [InlineData("ESSAY", 2, 1, false)]
    public void Question_option_rules(string type, int options, int correct, bool valid)
    {
        var list = Enumerable.Range(0, options).Select(i => O($"Phương án {i}", i < correct)).ToList();
        (QuestionRules.Validate(type, "Câu hỏi?", list) is null).Should().Be(valid);
    }

    [Fact(DisplayName = "Câu hỏi: không cho nội dung trống hoặc phương án trùng")]
    public void Question_text_rules()
    {
        QuestionRules.Validate("SINGLE", " ", [O("A", true), O("B")]).Should().NotBeNull();
        QuestionRules.Validate("SINGLE", "Hỏi?", [O("A", true), O(" ")]).Should().NotBeNull();
        QuestionRules.Validate("SINGLE", "Hỏi?", [O("Kho", true), O("kho ")]).Should().NotBeNull();
    }

    [Fact(DisplayName = "Câu hỏi: chuẩn hóa khóa A, B, C và đọc lại được JSON")]
    public void Question_normalize_roundtrip()
    {
        var normalized = QuestionRules.Normalize([O(" Nhập ", true), O("Xuất")]);
        normalized.Select(o => o.Key).Should().Equal("A", "B");
        var json = QuestionRules.ToJson(normalized);
        json.Should().Contain("\"isCorrect\":true");
        QuestionRules.FromJson(json).Should().BeEquivalentTo(normalized);
    }

    private static readonly ModuleCheck M1 = new(1, "Chương 1");

    private static ActivityCheck A(string type, int id = 10, bool material = true, int? duration = 600, decimal? pass = 80,
        string? instructions = "Nộp tệp", int questions = 3, int invalid = 0, bool required = true) =>
        new(id, 1, $"HĐ {id}", type, required, material, duration, pass, instructions, questions, invalid);

    private static List<ContentIssue> Check(string mode, params ActivityCheck[] activities) =>
        SubmitRules.Validate(mode, 4, true, [M1], activities);

    [Fact(DisplayName = "Gửi duyệt: khóa Self-paced đầy đủ thì hợp lệ")]
    public void Valid_self_paced() =>
        Check(DeliveryModes.SelfPaced, A("VIDEO", 1), A("DOCUMENT", 2), A("QUIZ", 3), A("ASSIGNMENT", 4)).Should().BeEmpty();

    [Fact(DisplayName = "Gửi duyệt: thiếu chương, thời lượng, giảng viên")]
    public void Missing_basics()
    {
        var issues = SubmitRules.Validate(DeliveryModes.SelfPaced, null, false, [], []);
        issues.Select(i => i.Message).Should().HaveCount(3)
            .And.Contain(m => m.Contains("giảng viên")).And.Contain(m => m.Contains("thời lượng")).And.Contain(m => m.Contains("chương"));
    }

    [Fact(DisplayName = "Gửi duyệt: chương rỗng bị báo lỗi kèm ModuleId")]
    public void Empty_module() =>
        SubmitRules.Validate(DeliveryModes.SelfPaced, 4, true, [M1, new ModuleCheck(2, "Chương 2")], [A("VIDEO")])
            .Should().ContainSingle(i => i.ModuleId == 2);

    [Fact(DisplayName = "Gửi duyệt: Self-paced không có buổi học; Blended cần buổi học và hoạt động tự học")]
    public void Delivery_mode_rules()
    {
        Check(DeliveryModes.SelfPaced, A("VIDEO", 1), A("SESSION", 2)).Should().ContainSingle(i => i.Message.Contains("tự học trực tuyến"));
        Check(DeliveryModes.Blended, A("VIDEO", 1)).Should().ContainSingle(i => i.Message.Contains("buổi học"));
        Check(DeliveryModes.Blended, A("SESSION", 1)).Should().ContainSingle(i => i.Message.Contains("tự học"));
        Check(DeliveryModes.Blended, A("SESSION", 1), A("QUIZ", 2)).Should().BeEmpty();
    }

    [Fact(DisplayName = "Gửi duyệt: quiz không có câu hỏi hoặc có câu sai, video thiếu thời lượng")]
    public void Activity_config_rules()
    {
        Check(DeliveryModes.SelfPaced, A("QUIZ", questions: 0)).Should().ContainSingle(i => i.ActivityId == 10 && i.Message.Contains("chưa có câu hỏi"));
        Check(DeliveryModes.SelfPaced, A("QUIZ", invalid: 2)).Should().ContainSingle(i => i.Message.Contains("2 câu hỏi không hợp lệ"));
        Check(DeliveryModes.SelfPaced, A("VIDEO", duration: null)).Should().ContainSingle(i => i.Message.Contains("thời lượng"));
        Check(DeliveryModes.SelfPaced, A("DOCUMENT", material: false)).Should().ContainSingle(i => i.Message.Contains("chưa có tệp"));
        Check(DeliveryModes.SelfPaced, A("ASSIGNMENT", instructions: null)).Should().ContainSingle();
    }

    [Fact(DisplayName = "Gửi duyệt: cần ít nhất một hoạt động bắt buộc")]
    public void Needs_required_activity() =>
        Check(DeliveryModes.SelfPaced, A("VIDEO", required: false)).Should().ContainSingle(i => i.Message.Contains("bắt buộc"));
}
