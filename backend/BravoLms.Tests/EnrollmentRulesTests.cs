using BravoLms.Api.Domain;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Quy tắc thuần Sprint 6: ghi danh dùng chung T1–T4 (BR-15, BR-16), đối tượng giao học, mở đăng ký.</summary>
public class EnrollmentRulesTests
{
    private static readonly DateTime T0 = new(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc);

    private static EnrollmentFact E(int id, string status, string? result = null, int completedDay = 0, DateOnly? due = null) =>
        new(id, status, result, completedDay == 0 ? null : T0.AddDays(completedDay), due);

    [Fact]
    public void T1_no_enrollment_creates_new() =>
        EnrollmentRules.Classify(Array.Empty<EnrollmentFact>()).Should().Be(new SituationResult(AssignSituation.New));

    [Theory]
    [InlineData(EnrollmentStatus.NotStarted)]
    [InlineData(EnrollmentStatus.InProgress)]
    public void T2_active_enrollment_is_shared(string status)
    {
        var existing = new[] { E(1, EnrollmentStatus.Cancelled), E(2, status) };
        EnrollmentRules.Classify(existing).Should().Be(new SituationResult(AssignSituation.Shared, 2));
        // Đang học thì luôn dùng chung, kể cả khi chương trình không công nhận kết quả cũ
        EnrollmentRules.Classify(existing, acceptPriorResult: false).Situation.Should().Be(AssignSituation.Shared);
    }

    [Fact]
    public void T3_passed_is_recognized_using_earliest_completion()
    {
        var existing = new[]
        {
            E(5, EnrollmentStatus.Completed, EnrollmentResults.Passed, completedDay: 9),
            E(3, EnrollmentStatus.Completed, EnrollmentResults.Passed, completedDay: 2),
            E(4, EnrollmentStatus.Closed, EnrollmentResults.Failed),
        };
        EnrollmentRules.Classify(existing).Should().Be(new SituationResult(AssignSituation.Recognized, 3));
    }

    [Fact]
    public void T3_without_accept_prior_result_creates_new()
    {
        var passedOnly = new[] { E(3, EnrollmentStatus.Completed, EnrollmentResults.Passed, completedDay: 2) };
        var r = EnrollmentRules.Classify(passedOnly, acceptPriorResult: false);
        r.Situation.Should().Be(AssignSituation.New);
        AssignSituation.CreatesEnrollment(r.Situation).Should().BeTrue();
    }

    [Theory]
    [InlineData(EnrollmentStatus.Closed, EnrollmentResults.Failed)]
    [InlineData(EnrollmentStatus.Withdrawn, null)]
    [InlineData(EnrollmentStatus.Cancelled, null)]
    public void T4_failed_or_cancelled_retakes(string status, string? result)
    {
        var r = EnrollmentRules.Classify(new[] { E(7, status, result) });
        r.Should().Be(new SituationResult(AssignSituation.Retake));
        AssignSituation.CreatesEnrollment(r.Situation).Should().BeTrue();
    }

    [Fact]
    public void Only_new_and_retake_create_enrollments()
    {
        AssignSituation.CreatesEnrollment(AssignSituation.Shared).Should().BeFalse();
        AssignSituation.CreatesEnrollment(AssignSituation.Recognized).Should().BeFalse();
        AssignSituation.CreatesEnrollment(AssignSituation.Skipped).Should().BeFalse();
    }

    [Fact]
    public void Shared_enrollment_due_later_than_assignment_warns()
    {
        var due = new DateOnly(2027, 3, 1);
        EnrollmentRules.DueLaterThan(null, due).Should().BeTrue();
        EnrollmentRules.DueLaterThan(due.AddDays(5), due).Should().BeTrue();
        EnrollmentRules.DueLaterThan(due, due).Should().BeFalse();
        EnrollmentRules.DueLaterThan(due.AddDays(5), null).Should().BeFalse();
    }

    [Fact]
    public void New_due_date_falls_back_to_class_end()
    {
        var end = new DateOnly(2027, 2, 26);
        EnrollmentRules.NewDueDate(null, end).Should().Be(end);
        EnrollmentRules.NewDueDate(new DateOnly(2027, 3, 1), end).Should().Be(new DateOnly(2027, 3, 1));
        EnrollmentRules.NewDueDate(null, null).Should().BeNull();
    }

    [Fact]
    public void Open_window()
    {
        EnrollmentRules.IsOpenAt(null, null, T0).Should().BeTrue();
        EnrollmentRules.IsOpenAt(T0.AddDays(1), null, T0).Should().BeFalse();
        EnrollmentRules.IsOpenAt(T0.AddDays(-1), T0, T0).Should().BeFalse();
        EnrollmentRules.IsOpenAt(T0.AddDays(-1), T0.AddDays(1), T0).Should().BeTrue();
    }

    [Fact]
    public void Department_target_includes_sub_departments()
    {
        var parentOf = new Dictionary<int, int?> { [1] = null, [2] = 1, [3] = 2, [4] = null, [5] = 4 };
        OrgRules.WithDescendants(parentOf, new[] { 2 }).Should().BeEquivalentTo(new[] { 2, 3 });
        OrgRules.WithDescendants(parentOf, new[] { 1, 4 }).Should().BeEquivalentTo(new[] { 1, 2, 3, 4, 5 });
    }
}
