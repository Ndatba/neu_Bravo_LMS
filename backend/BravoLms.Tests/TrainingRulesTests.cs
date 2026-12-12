using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Quy tắc thuần Sprint 5: chương trình đào tạo, lớp Blended, buổi học.</summary>
public class TrainingRulesTests
{
    private static readonly Dictionary<int, string> Codes = new() { [1] = "ERP-101", [2] = "SQL-101", [3] = "TK-201" };

    [Theory]
    [InlineData("ONB-TK", true)]
    [InlineData("ERP-2027.01_A", true)]
    [InlineData("onb", false)]
    [InlineData("ĐT-01", false)]
    [InlineData("-ABC", false)]
    [InlineData("A B", false)]
    public void Code_format(string code, bool ok) => PathRules.IsValidCode(code).Should().Be(ok);

    [Fact]
    public void Path_courses_valid_when_prerequisite_comes_first() =>
        PathRules.ValidateCourses([new(1), new(2, false), new(3, true, 1)], Codes).Should().BeNull();

    [Fact]
    public void Path_courses_reject_duplicates_self_missing_and_later_prerequisite()
    {
        PathRules.ValidateCourses([new(1), new(1)], Codes).Should().Contain("ERP-101").And.Contain("hai lần");
        PathRules.ValidateCourses([new(1, true, 1)], Codes).Should().Contain("chính nó");
        PathRules.ValidateCourses([new(3, true, 2)], Codes).Should().Contain("phải thuộc chương trình");
        // Tiên quyết đứng sau → chặn (đồng thời loại trừ vòng lặp A cần B, B cần A)
        PathRules.ValidateCourses([new(3, true, 1), new(1)], Codes).Should().Contain("phải đứng trước");
        PathRules.ValidateCourses([new(1, true, 3), new(3, true, 1)], Codes).Should().NotBeNull();
    }

    [Fact]
    public void Activation_requires_courses_required_one_and_published_active_courses()
    {
        PathRules.ActivationIssues([]).Should().ContainSingle().Which.Should().Contain("chưa có khóa");
        PathRules.ActivationIssues([new("A", CourseStatus.Active, true, false)]).Should().ContainSingle().Which.Should().Contain("bắt buộc");
        PathRules.ActivationIssues([
            new("A", CourseStatus.Active, true, true),
            new("B", CourseStatus.Active, false, false),
            new("C", CourseStatus.Archived, true, false),
        ]).Should().BeEquivalentTo("Khóa B chưa có phiên bản xuất bản.", "Khóa C đã ngừng hoạt động.");
        PathRules.ActivationIssues([new("A", CourseStatus.Active, true, true)]).Should().BeEmpty();
    }

    private static DateTime LocalToUtc(int y, int m, int d, int h, int min = 0) =>
        new DateTime(y, m, d, h, min, 0, DateTimeKind.Utc) - ClassRules.LocalOffset;

    [Fact]
    public void Session_must_lie_within_class_dates_in_local_time()
    {
        var start = new DateOnly(2027, 1, 13);
        var end = new DateOnly(2027, 1, 22);
        ClassRules.ValidateSessionTime(start, end, LocalToUtc(2027, 1, 13, 8), LocalToUtc(2027, 1, 13, 11)).Should().BeNull();
        // 06:00 sáng 13/01 giờ VN là 23:00 ngày 12/01 UTC — vẫn hợp lệ vì so theo giờ VN
        ClassRules.ValidateSessionTime(start, end, LocalToUtc(2027, 1, 13, 6), LocalToUtc(2027, 1, 13, 7)).Should().BeNull();
        ClassRules.ValidateSessionTime(start, end, LocalToUtc(2027, 1, 12, 9), LocalToUtc(2027, 1, 12, 11)).Should().Contain("thời gian lớp");
        ClassRules.ValidateSessionTime(start, end, LocalToUtc(2027, 1, 23, 9), LocalToUtc(2027, 1, 23, 11)).Should().Contain("thời gian lớp");
        ClassRules.ValidateSessionTime(start, end, LocalToUtc(2027, 1, 14, 11), LocalToUtc(2027, 1, 14, 9)).Should().Contain("sau giờ bắt đầu");
        ClassRules.ValidateSessionTime(start, end, LocalToUtc(2027, 1, 14, 22), LocalToUtc(2027, 1, 15, 1)).Should().Contain("cùng một ngày");
        ClassRules.ValidateDates(end, start).Should().NotBeNull();
    }

    [Fact]
    public void Overlap_ignores_self_and_touching_slots()
    {
        var a = new SessionSlot(1, 7, LocalToUtc(2027, 1, 13, 8), LocalToUtc(2027, 1, 13, 10));
        ClassRules.FirstOverlap([a], null, LocalToUtc(2027, 1, 13, 9), LocalToUtc(2027, 1, 13, 11)).Should().Be(a);
        ClassRules.FirstOverlap([a], 1, LocalToUtc(2027, 1, 13, 9), LocalToUtc(2027, 1, 13, 11)).Should().BeNull();
        ClassRules.FirstOverlap([a], null, LocalToUtc(2027, 1, 13, 10), LocalToUtc(2027, 1, 13, 12)).Should().BeNull();
    }

    [Fact]
    public void Schedule_status_follows_required_session_activities()
    {
        ClassRules.ScheduleStatus(ClassStatus.Draft, [10, 11], [10]).Should().Be(ClassStatus.Draft);
        ClassRules.ScheduleStatus(ClassStatus.Draft, [10, 11], [10, 11, 12]).Should().Be(ClassStatus.Scheduled);
        ClassRules.ScheduleStatus(ClassStatus.Scheduled, [10], []).Should().Be(ClassStatus.Draft);
        // Không có hoạt động bắt buộc: cần ít nhất một buổi
        ClassRules.ScheduleStatus(ClassStatus.Draft, [], []).Should().Be(ClassStatus.Draft);
        ClassRules.ScheduleStatus(ClassStatus.Draft, [], [12]).Should().Be(ClassStatus.Scheduled);
        // Trạng thái sau lập lịch không bị tính lại
        ClassRules.ScheduleStatus(ClassStatus.InProgress, [10], []).Should().Be(ClassStatus.InProgress);
        ClassRules.ScheduleStatus(ClassStatus.Cancelled, [], [12]).Should().Be(ClassStatus.Cancelled);
    }

    [Fact]
    public void Start_and_complete_depend_on_start_date()
    {
        var today = new DateOnly(2027, 1, 13);
        ClassRules.ShouldStart(ClassStatus.Scheduled, today, today).Should().BeTrue();
        ClassRules.ShouldStart(ClassStatus.Draft, today, today).Should().BeFalse();
        ClassRules.ShouldStart(ClassStatus.Scheduled, today.AddDays(1), today).Should().BeFalse();
        ClassRules.CanComplete(ClassStatus.InProgress, today.AddDays(5), today).Should().BeTrue();
        ClassRules.CanComplete(ClassStatus.Scheduled, today, today).Should().BeTrue();
        ClassRules.CanComplete(ClassStatus.Scheduled, today.AddDays(1), today).Should().BeFalse();
        ClassRules.CanComplete(ClassStatus.Draft, today, today).Should().BeFalse();
        ClassRules.IsOpen(ClassStatus.Completed).Should().BeFalse();
    }
}
