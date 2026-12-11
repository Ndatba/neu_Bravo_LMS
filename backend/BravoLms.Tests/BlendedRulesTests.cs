using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Quy tắc học Blended (S9): điểm danh, hoàn thành buổi học, lịch, nhắc hạn, chốt kết quả.</summary>
public class BlendedRulesTests
{
    private static readonly DateTime Start = new(2027, 1, 11, 11, 0, 0, DateTimeKind.Utc); // 18:00 giờ VN

    [Fact]
    public void Attendance_opens_30_minutes_before_start_and_never_for_cancelled()
    {
        BlendedRules.AttendanceBlock(SessionStatus.Planned, ClassStatus.InProgress, Start, Start.AddMinutes(-31)).Should().Contain("Chưa tới giờ");
        BlendedRules.AttendanceBlock(SessionStatus.Planned, ClassStatus.InProgress, Start, Start.AddMinutes(-30)).Should().BeNull();
        BlendedRules.AttendanceBlock(SessionStatus.Done, ClassStatus.Completed, Start, Start.AddDays(3)).Should().BeNull(); // sửa sau khi lớp kết thúc
        BlendedRules.AttendanceBlock(SessionStatus.Cancelled, ClassStatus.InProgress, Start, Start.AddHours(1)).Should().Contain("hủy");
        BlendedRules.AttendanceBlock(SessionStatus.Planned, ClassStatus.Cancelled, Start, Start.AddHours(1)).Should().NotBeNull();
    }

    [Theory]
    [InlineData(AttendanceStatus.Present, true)]
    [InlineData(AttendanceStatus.Late, true)]
    [InlineData(AttendanceStatus.Absent, false)]
    [InlineData(AttendanceStatus.Excused, false)]
    [InlineData(null, false)]
    public void Required_attendance_needs_present_or_late(string? status, bool completed) =>
        BlendedRules.SessionActivityCompleted(true, [new(SessionStatus.Done, status)]).Should().Be(completed);

    [Fact]
    public void Makeup_session_counts_and_cancelled_session_does_not()
    {
        // Vắng buổi chính, có mặt buổi bù → hoàn thành
        BlendedRules.SessionActivityCompleted(true, [new(SessionStatus.Done, AttendanceStatus.Absent), new(SessionStatus.Done, AttendanceStatus.Present)])
            .Should().BeTrue();
        // Điểm danh còn sót trên buổi đã hủy không tính
        BlendedRules.SessionActivityCompleted(true, [new(SessionStatus.Cancelled, AttendanceStatus.Present)]).Should().BeFalse();
    }

    [Fact]
    public void Session_without_required_attendance_completes_when_held()
    {
        BlendedRules.SessionActivityCompleted(false, [new(SessionStatus.Planned, null)]).Should().BeFalse();
        BlendedRules.SessionActivityCompleted(false, [new(SessionStatus.Done, AttendanceStatus.Absent)]).Should().BeTrue();
        BlendedRules.SessionActivityCompleted(false, []).Should().BeFalse();
    }

    [Fact]
    public void Schedule_range_is_limited_and_uses_vietnam_day_bounds()
    {
        var d = new DateOnly(2027, 1, 1);
        BlendedRules.ValidateRange(d, d.AddDays(61)).Should().BeNull();
        BlendedRules.ValidateRange(d, d.AddDays(62)).Should().Contain("62");
        BlendedRules.ValidateRange(d, d.AddDays(-1)).Should().NotBeNull();
        var (from, to) = BlendedRules.UtcBounds(d, d);
        from.Should().Be(new DateTime(2026, 12, 31, 17, 0, 0, DateTimeKind.Utc));
        to.Should().Be(new DateTime(2027, 1, 1, 17, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Due_reminder_window_is_today_to_three_days_ahead()
    {
        var today = new DateOnly(2027, 1, 10);
        BlendedRules.ShouldRemindDue(today, today).Should().BeTrue();
        BlendedRules.ShouldRemindDue(today.AddDays(3), today).Should().BeTrue();
        BlendedRules.ShouldRemindDue(today.AddDays(4), today).Should().BeFalse();
        BlendedRules.ShouldRemindDue(today.AddDays(-1), today).Should().BeFalse(); // đã quá hạn: không nhắc "sắp đến hạn"
        BlendedRules.ShouldRemindDue(null, today).Should().BeFalse();
    }

    [Fact]
    public void Finalize_requires_completed_class_and_no_pending_grading()
    {
        BlendedRules.FinalizeIssues(ClassStatus.InProgress, false, 0).Should().ContainSingle(i => i.Contains("Kết thúc lớp"));
        BlendedRules.FinalizeIssues(ClassStatus.Completed, false, 2).Should().ContainSingle(i => i.Contains("2 bài"));
        BlendedRules.FinalizeIssues(ClassStatus.Completed, true, 0).Should().ContainSingle(i => i.Contains("đã được chốt"));
        BlendedRules.FinalizeIssues(ClassStatus.Completed, false, 0).Should().BeEmpty();
    }
}
