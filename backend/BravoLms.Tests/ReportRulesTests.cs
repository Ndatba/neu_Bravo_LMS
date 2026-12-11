using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Quy tắc báo cáo (BR-14, NFR-D05): mẫu số, làm tròn, kỳ báo cáo theo giờ VN, hoàn thành/quá hạn chương trình.</summary>
public class ReportRulesTests
{
    [Theory]
    [InlineData(2, 6, 33.3)]
    [InlineData(2, 3, 66.7)]
    [InlineData(1, 8, 12.5)]
    [InlineData(1, 16, 6.3)] // 6,25 → làm tròn xa 0
    [InlineData(5, 5, 100.0)]
    [InlineData(0, 4, 0.0)]
    public void Rate_rounds_to_one_decimal(int num, int den, double expected) =>
        ReportRules.Rate(num, den).Should().Be((decimal)expected);

    [Fact]
    public void Rate_with_empty_denominator_is_null_not_zero() => ReportRules.Rate(0, 0).Should().BeNull();

    [Theory]
    [InlineData(EnrollmentStatus.NotStarted, true)]
    [InlineData(EnrollmentStatus.InProgress, true)]
    [InlineData(EnrollmentStatus.Completed, true)]
    [InlineData(EnrollmentStatus.Closed, true)]
    [InlineData(EnrollmentStatus.Withdrawn, false)]
    [InlineData(EnrollmentStatus.Cancelled, false)]
    public void Withdrawn_and_cancelled_are_excluded_from_denominator(string status, bool valid) =>
        ReportRules.IsValid(status).Should().Be(valid);

    [Fact]
    public void Overdue_only_for_active_enrollment_past_due()
    {
        var today = new DateOnly(2026, 12, 12);
        ReportRules.IsOverdue(EnrollmentStatus.InProgress, today.AddDays(-1), today).Should().BeTrue();
        ReportRules.IsOverdue(EnrollmentStatus.NotStarted, today, today).Should().BeFalse(); // hạn hôm nay chưa quá
        ReportRules.IsOverdue(EnrollmentStatus.Completed, today.AddDays(-5), today).Should().BeFalse();
        ReportRules.IsOverdue(EnrollmentStatus.Closed, today.AddDays(-5), today).Should().BeFalse();
        ReportRules.IsOverdue(EnrollmentStatus.InProgress, null, today).Should().BeFalse();
    }

    [Fact]
    public void Period_uses_vietnam_whole_days()
    {
        var (from, to) = ReportRules.Period(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        from.Should().Be(new DateTime(2026, 10, 31, 17, 0, 0, DateTimeKind.Utc));
        to.Should().Be(new DateTime(2026, 11, 30, 17, 0, 0, DateTimeKind.Utc));
        // 23:30 ngày 30/11 giờ VN vẫn thuộc kỳ, 00:10 ngày 1/12 giờ VN thì không
        ReportRules.InPeriod(new DateTime(2026, 11, 30, 16, 30, 0, DateTimeKind.Utc), from, to).Should().BeTrue();
        ReportRules.InPeriod(new DateTime(2026, 11, 30, 17, 10, 0, DateTimeKind.Utc), from, to).Should().BeFalse();
        ReportRules.InPeriod(new DateTime(2026, 10, 31, 16, 59, 0, DateTimeKind.Utc), from, to).Should().BeFalse();
        ReportRules.Period(null, null).Should().Be(((DateTime?)null, (DateTime?)null));
        FluentActions.Invoking(() => ReportRules.Period(new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 1)))
            .Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Path_completed_needs_every_required_course()
    {
        ReportRules.PathCompleted(2, 2).Should().BeTrue();
        ReportRules.PathCompleted(2, 1).Should().BeFalse();
        ReportRules.PathCompleted(0, 0).Should().BeFalse(); // không có khóa bắt buộc → không tự hoàn thành
        var today = new DateOnly(2026, 12, 12);
        ReportRules.PathOverdue(false, today.AddDays(-1), today).Should().BeTrue();
        ReportRules.PathOverdue(true, today.AddDays(-1), today).Should().BeFalse();
        ReportRules.PathOverdue(false, null, today).Should().BeFalse();
    }

    [Theory]
    [InlineData(AttendanceStatus.Present, true)]
    [InlineData(AttendanceStatus.Late, true)]
    [InlineData(AttendanceStatus.Absent, false)]
    [InlineData(AttendanceStatus.Excused, false)]
    [InlineData(null, false)]
    public void Attendance_counts_present_and_late(string? status, bool attended) => ReportRules.Attended(status).Should().Be(attended);

    [Fact]
    public void Source_labels()
    {
        ReportRules.SourceLabel(false, null, false).Should().Be("Tự đăng ký");
        ReportRules.SourceLabel(true, "ONB-TK", false).Should().Be("Chương trình ONB-TK");
        ReportRules.SourceLabel(true, null, true).Should().Be("Giao lớp");
        ReportRules.SourceLabel(true, null, false).Should().Be("Giao khóa");
    }
}
