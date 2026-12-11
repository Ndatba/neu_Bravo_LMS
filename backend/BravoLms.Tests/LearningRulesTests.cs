using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Quy tắc học Self-paced (Sprint 7): chặn tua video, tiên quyết, tiến độ, hoàn thành, đối tượng mở đăng ký.</summary>
public class LearningRulesTests
{
    private const int Duration = 900;

    [Fact]
    public void Continuous_playback_advances_watched_seconds()
    {
        LearningRules.AdvanceWatched(0, 0, 10, elapsedSec: 10, Duration).Should().Be(10);
        LearningRules.AdvanceWatched(10, 10, 20.7, elapsedSec: 10, Duration).Should().Be(20);
        // phát 2× trong 10 giây vẫn được tính
        LearningRules.AdvanceWatched(20, 20, 40, elapsedSec: 10, Duration).Should().Be(40);
    }

    [Fact]
    public void Seeking_forward_is_not_counted()
    {
        // tua tới 300 rồi xem 10 giây: đoạn chưa nối liền phần đã xem
        LearningRules.AdvanceWatched(10, 300, 310, elapsedSec: 10, Duration).Should().Be(10);
        // báo một đoạn dài hơn thời gian thực: chỉ tính phần tương ứng 2 × thời gian + dung sai
        LearningRules.AdvanceWatched(10, 10, 900, elapsedSec: 10, Duration).Should().Be(10 + 20 + LearningRules.HeartbeatToleranceSec);
        // gửi dồn dập (không có thời gian trôi): gần như không tăng
        LearningRules.AdvanceWatched(10, 10, 60, elapsedSec: 0, Duration).Should().Be(10 + LearningRules.HeartbeatToleranceSec);
        // tối đa 60 giây mỗi nhịp dù để lâu
        LearningRules.AdvanceWatched(0, 0, 500, elapsedSec: 3600, Duration).Should().Be(LearningRules.MaxHeartbeatSpanSec);
    }

    [Fact]
    public void Rewatching_and_invalid_segments_keep_watched_seconds()
    {
        LearningRules.AdvanceWatched(100, 50, 60, 10, Duration).Should().Be(100);
        LearningRules.AdvanceWatched(100, 60, 50, 10, Duration).Should().Be(100);
        LearningRules.AdvanceWatched(100, -5, 10, 10, Duration).Should().Be(100);
        LearningRules.AdvanceWatched(895, 895, 905, 10, Duration).Should().Be(Duration);
    }

    [Theory]
    [InlineData(810, 90, true)]
    [InlineData(809, 90, false)]
    [InlineData(450, 50, true)]
    [InlineData(900, null, true)]
    public void Video_completion_follows_min_watch_percent(int watched, int? minPercent, bool expected) =>
        LearningRules.VideoCompleted(watched, Duration, (byte?)minPercent).Should().Be(expected);

    [Fact]
    public void Watch_percent_is_watched_over_duration()
    {
        LearningRules.WatchPercent(450, 900).Should().Be(50m);
        LearningRules.WatchPercent(null, 900).Should().Be(0m);
        LearningRules.WatchPercent(10, null).Should().Be(0m);
    }

    [Fact]
    public void Document_requires_confirmation_only_when_configured()
    {
        LearningRules.DocumentCompleted(requireReadConfirm: true, opened: true, readConfirmed: false).Should().BeFalse();
        LearningRules.DocumentCompleted(true, true, true).Should().BeTrue();
        LearningRules.DocumentCompleted(false, true, false).Should().BeTrue();
    }

    private static readonly ActivityFacts Video = new(1, ActivityTypes.Video, true, null, "Video tổng quan");
    private static readonly ActivityFacts Doc = new(2, ActivityTypes.Document, true, null, "Tài liệu");
    private static readonly ActivityFacts Quiz = new(3, ActivityTypes.Quiz, true, 1, "Bài kiểm tra");
    private static readonly ActivityFacts Extra = new(4, ActivityTypes.Video, false, null, "Video tham khảo");
    private static readonly ActivityFacts[] All = { Video, Doc, Quiz, Extra };
    private static readonly Dictionary<int, ActivityFacts> Map = All.ToDictionary(a => a.ActivityId);

    [Fact]
    public void Prerequisite_locks_until_completed_and_explains()
    {
        LearningRules.LockReason(Quiz, Map, new HashSet<int>()).Should().Contain("Video tổng quan");
        LearningRules.LockReason(Quiz, Map, new HashSet<int> { 1 }).Should().BeNull();
        LearningRules.LockReason(Doc, Map, new HashSet<int>()).Should().BeNull();
    }

    [Fact]
    public void Progress_counts_required_activities_only()
    {
        LearningRules.ProgressPercent(All, new HashSet<int> { 1, 4 }).Should().Be(33.33m);
        LearningRules.ProgressPercent(All, new HashSet<int> { 1, 2, 3 }).Should().Be(100m);
        LearningRules.ProgressPercent(new[] { Extra }, new HashSet<int> { 4 }).Should().Be(0m);
    }

    [Fact]
    public void Course_completes_only_when_every_required_activity_is_completed()
    {
        LearningRules.CourseCompleted(All, new HashSet<int> { 1, 2, 4 }).Should().BeFalse(); // quiz chưa đạt (AT-08)
        LearningRules.CourseCompleted(All, new HashSet<int> { 1, 2, 3 }).Should().BeTrue();
        LearningRules.CourseCompleted(new[] { Extra }, new HashSet<int> { 4 }).Should().BeFalse();
    }

    [Fact]
    public void Self_registration_due_date()
    {
        var today = new DateOnly(2027, 1, 1);
        LearningRules.SelfDueDate(today, 30, null).Should().Be(new DateOnly(2027, 1, 31));
        LearningRules.SelfDueDate(today, null, null).Should().BeNull();
        LearningRules.SelfDueDate(today, 30, new DateOnly(2027, 2, 15)).Should().Be(new DateOnly(2027, 2, 15));
    }

    [Fact]
    public void Open_target_matches_department_ancestors_and_position()
    {
        var parents = new Dictionary<int, int?> { [1] = null, [2] = 1, [3] = 2, [9] = null };
        var mine = RegistrationRules.WithAncestors(parents, 3);
        mine.Should().BeEquivalentTo(new[] { 1, 2, 3 });
        RegistrationRules.Matches(new OpenTarget(TargetTypes.Department, 1), mine, 5).Should().BeTrue(); // mở cho phòng ban cấp trên
        RegistrationRules.Matches(new OpenTarget(TargetTypes.Department, 9), mine, 5).Should().BeFalse();
        RegistrationRules.Matches(new OpenTarget(TargetTypes.Position, 5), mine, 5).Should().BeTrue();
        RegistrationRules.Matches(new OpenTarget(TargetTypes.Position, 6), mine, null).Should().BeFalse();
        RegistrationRules.Matches(new OpenTarget(TargetTypes.All_, null), mine, null).Should().BeTrue();
        RegistrationRules.Matches(new OpenTarget(TargetTypes.User, 3), mine, 5).Should().BeFalse();
    }
}
