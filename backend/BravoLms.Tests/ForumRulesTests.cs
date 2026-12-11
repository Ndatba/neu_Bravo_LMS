using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Kiểm thử đơn vị quy tắc diễn đàn (FR05, PL-07, giả định 7).</summary>
public class ForumRulesTests
{
    private static readonly ForumMembership Outsider = new(false, false, false, false, false);
    private static readonly ForumMembership Learner = new(false, false, false, true, true);
    private static readonly ForumMembership Former = new(false, false, false, true, false);
    private static readonly ForumMembership Moderator = new(false, true, false, false, false);
    private static readonly ForumMembership Manager = new(true, false, false, false, false);
    private static readonly ForumMembership TeacherOfOtherClass = new(false, false, true, false, false);

    [Fact]
    public void Outsider_cannot_view_any_forum()
    {
        ForumRules.Evaluate(Outsider, enabled: true, readOnly: false).CanView.Should().BeFalse();
        ForumRules.Evaluate(Outsider, enabled: false, readOnly: false).CanView.Should().BeFalse();
    }

    [Fact]
    public void Active_learner_views_and_posts_when_open()
    {
        var a = ForumRules.Evaluate(Learner, true, false);
        a.Should().Be(new ForumAccess(true, false, true, null));
    }

    [Fact]
    public void Read_only_forum_is_viewable_but_nobody_posts()
    {
        foreach (var m in new[] { Learner, Moderator, Manager })
        {
            var a = ForumRules.Evaluate(m, true, readOnly: true);
            a.CanView.Should().BeTrue();
            a.CanPost.Should().BeFalse();
            a.PostBlock.Should().Be(ForumRules.ReadOnlyMessage);
        }
    }

    [Fact]
    public void Disabled_forum_is_hidden_from_members_but_kept_for_moderators()
    {
        ForumRules.Evaluate(Learner, enabled: false, false).CanView.Should().BeFalse();
        ForumRules.Evaluate(TeacherOfOtherClass, enabled: false, false).CanView.Should().BeFalse();
        var mod = ForumRules.Evaluate(Moderator, enabled: false, false);
        mod.Should().Be(new ForumAccess(true, true, false, ForumRules.ClosedMessage));
        ForumRules.Evaluate(Manager, enabled: false, false).CanView.Should().BeTrue();
    }

    [Fact]
    public void Former_learner_only_reads()
    {
        var a = ForumRules.Evaluate(Former, true, false);
        a.CanView.Should().BeTrue();
        a.CanPost.Should().BeFalse();
        a.PostBlock.Should().Be(ForumRules.FormerMemberMessage);
    }

    [Fact]
    public void Participating_instructor_posts_but_does_not_moderate()
    {
        ForumRules.Evaluate(TeacherOfOtherClass, true, false).Should().Be(new ForumAccess(true, false, true, null));
        ForumRules.Evaluate(Moderator, true, false).Should().Be(new ForumAccess(true, true, true, null));
    }

    [Theory]
    [InlineData(true, null, "nội dung", "Chủ đề phải có tiêu đề.")]
    [InlineData(true, "  ", "nội dung", "Chủ đề phải có tiêu đề.")]
    [InlineData(true, "Tiêu đề", " \n ", "Nội dung không được để trống.")]
    [InlineData(false, null, "", "Nội dung không được để trống.")]
    [InlineData(false, null, "Phản hồi không cần tiêu đề", null)]
    [InlineData(true, "Tiêu đề", "Nội dung", null)]
    public void Validates_title_and_content(bool isTopic, string? title, string? content, string? expected) =>
        ForumRules.ValidateText(isTopic, title, content).Should().Be(expected);

    [Fact]
    public void Rejects_too_long_text()
    {
        ForumRules.ValidateText(true, new string('a', ForumRules.TitleMax + 1), "x").Should().Contain("Tiêu đề tối đa");
        ForumRules.ValidateText(false, null, new string('a', ForumRules.ContentMax + 1)).Should().Contain("Nội dung tối đa");
        ForumRules.CleanContent("  dòng 1\r\ndòng 2  ").Should().Be("dòng 1\ndòng 2");
    }

    [Fact]
    public void Only_author_edits_own_visible_post_while_allowed_to_post()
    {
        var open = ForumRules.Evaluate(Learner, true, false);
        ForumRules.EditBlock(true, open, false).Should().BeNull();
        ForumRules.EditBlock(false, open, false).Should().Contain("của mình");
        ForumRules.EditBlock(true, open, isHidden: true).Should().Contain("bị ẩn");
        ForumRules.EditBlock(true, ForumRules.Evaluate(Learner, true, true), false).Should().Be(ForumRules.ReadOnlyMessage);
        // Người điều hành cũng không sửa bài người khác — chỉ ẩn
        ForumRules.EditBlock(false, ForumRules.Evaluate(Moderator, true, false), false).Should().NotBeNull();
    }

    [Fact]
    public void Accept_requires_author_or_moderator_and_reply_of_same_topic()
    {
        var learner = ForumRules.Evaluate(Learner, true, false);
        var mod = ForumRules.Evaluate(Moderator, true, false);
        ForumRules.AcceptBlock(isTopicAuthor: true, learner, topicId: 10, replyParentId: 10, replyHidden: false, clearing: false).Should().BeNull();
        ForumRules.AcceptBlock(false, learner, 10, 10, false, false).Should().Contain("người tạo chủ đề");
        ForumRules.AcceptBlock(false, mod, 10, 10, false, false).Should().BeNull();
        ForumRules.AcceptBlock(true, learner, 10, replyParentId: 11, false, false).Should().Contain("thuộc chủ đề này");
        ForumRules.AcceptBlock(true, learner, 10, replyParentId: null, false, false).Should().Contain("thuộc chủ đề này");
        ForumRules.AcceptBlock(true, learner, 10, 10, replyHidden: true, false).Should().Contain("bị ẩn");
        ForumRules.AcceptBlock(true, learner, 10, null, false, clearing: true).Should().BeNull();
        // Tác giả đã hết quyền đăng (diễn đàn chỉ đọc) không đổi được; người điều hành vẫn xác nhận được
        ForumRules.AcceptBlock(true, ForumRules.Evaluate(Learner, true, true), 10, 10, false, false).Should().Be(ForumRules.ReadOnlyMessage);
        ForumRules.AcceptBlock(false, ForumRules.Evaluate(Moderator, true, true), 10, 10, false, false).Should().BeNull();
    }

    [Fact]
    public void Reply_recipients_are_author_repliers_and_instructors_without_actor()
    {
        ForumRules.ReplyRecipients(topicAuthor: 1, previousRepliers: [2, 3, 1, 5], instructors: [4, 5], actor: 3)
            .Should().BeEquivalentTo([1, 2, 5, 4]);
        ForumRules.ReplyRecipients(1, [], [4], actor: 1).Should().BeEquivalentTo([4]);
        ForumRules.ReplyRecipients(1, [2], [4], actor: 9, canView: u => u != 2).Should().BeEquivalentTo([1, 4]);
    }

    [Fact]
    public void Last_activity_is_latest_reply_or_creation()
    {
        var created = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        ForumRules.LastActivity(created, null).Should().Be(created);
        ForumRules.LastActivity(created, created.AddHours(5)).Should().Be(created.AddHours(5));
    }

    [Fact]
    public void Fold_removes_vietnamese_accents() =>
        TextFold.Fold("Đăng ký BÁO CÁO tồn kho").Should().Be("dang ky bao cao ton kho");
}
