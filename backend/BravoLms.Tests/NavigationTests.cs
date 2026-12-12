using System.Net;
using System.Net.Http.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Features.Auth;
using BravoLms.Api.Features.Courses;
using BravoLms.Api.Features.Reports;
using BravoLms.Api.Features.Training;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Vai trò đang sử dụng (header X-Active-Role) và các API cho màn Quản lý ghi danh, Hồ sơ đào tạo.</summary>
[Collection("db")]
public class NavigationTests(ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private static async Task<HttpStatusCode> As(HttpClient c, string? role, string url)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        if (role is not null) req.Headers.Add(ActiveRole.Header, role);
        return (await c.SendAsync(req)).StatusCode;
    }

    [Fact]
    public async Task Active_role_only_narrows_permissions()
    {
        var tm = await host.LoginAsync("qldt"); // EMP + TM
        (await As(tm, null, "/api/enrollments")).Should().Be(HttpStatusCode.OK);
        (await As(tm, "TM", "/api/enrollments")).Should().Be(HttpStatusCode.OK);
        (await As(tm, "EMP", "/api/enrollments")).Should().Be(HttpStatusCode.Forbidden);
        (await As(tm, "EMP", "/api/my/courses")).Should().Be(HttpStatusCode.OK);
        // Không tự nâng quyền bằng header
        (await As(tm, "ADM", "/api/admin/users")).Should().Be(HttpStatusCode.Forbidden);
        var nv = await host.LoginAsync("nv.an");
        (await As(nv, "TM", "/api/enrollments")).Should().Be(HttpStatusCode.Forbidden);
        // Phiên giữ nguyên mọi vai trò
        (await tm.GetFromJsonAsync<MeResponse>("/api/auth/me"))!.Roles.Should().Contain(["EMP", "TM"]);
    }

    [Fact]
    public async Task Enrollment_filters_and_detail()
    {
        var tm = await host.LoginAsync("qldt");
        var all = (await tm.GetFromJsonAsync<PagedResult<EnrollmentListItem>>("/api/enrollments?pageSize=100"))!;
        all.Items.Should().NotBeEmpty();
        var blended = (await tm.GetFromJsonAsync<PagedResult<EnrollmentListItem>>("/api/enrollments?pageSize=100&deliveryMode=BLENDED"))!;
        blended.Items.Should().OnlyContain(e => e.ClassId != null);
        (blended.Total + (await tm.GetFromJsonAsync<PagedResult<EnrollmentListItem>>("/api/enrollments?deliveryMode=SELF_PACED"))!.Total)
            .Should().Be(all.Total);
        (await tm.GetFromJsonAsync<PagedResult<EnrollmentListItem>>("/api/enrollments?pageSize=100&result=PASSED"))!
            .Items.Should().OnlyContain(e => e.Result == "PASSED");

        var first = all.Items[0];
        var d = (await tm.GetFromJsonAsync<EnrollmentDetail>($"/api/enrollments/{first.EnrollmentId}"))!;
        d.Info.Should().BeEquivalentTo(first);
        d.Activities.Should().NotBeEmpty();
        (await tm.GetAsync("/api/enrollments/99999999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await (await host.LoginAsync("nv.an")).GetAsync($"/api/enrollments/{first.EnrollmentId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Instructor_sees_self_paced_learners_and_report_of_own_courses_only()
    {
        var tm = await host.LoginAsync("qldt");
        var courses = (await tm.GetFromJsonAsync<PagedResult<CourseListItem>>("/api/courses?pageSize=200"))!.Items;
        int erp = courses.Single(c => c.Code == "ERP-101").CourseId, tk = courses.Single(c => c.Code == "TK-201").CourseId;
        var lan = await host.LoginAsync("gv.lan");
        var minh = await host.LoginAsync("gv.minh");

        // Danh sách học viên khóa Self-paced phụ trách: khớp với QLĐT
        var mine = (await lan.GetFromJsonAsync<PagedResult<EnrollmentListItem>>($"/api/enrollments?courseId={erp}&pageSize=100"))!;
        mine.Items.Should().NotBeEmpty().And.OnlyContain(e => e.CourseId == erp && e.ClassId == null);
        mine.Total.Should().Be((await tm.GetFromJsonAsync<PagedResult<EnrollmentListItem>>($"/api/enrollments?courseId={erp}"))!.Total);
        (await lan.GetAsync($"/api/enrollments/{mine.Items[0].EnrollmentId}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await lan.GetAsync("/api/enrollments")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await lan.GetAsync($"/api/enrollments?courseId={tk}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await minh.GetAsync($"/api/enrollments?courseId={erp}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        // Phụ trách nội dung khóa Blended không mở ra học viên các lớp không được phân công
        (await minh.GetFromJsonAsync<PagedResult<EnrollmentListItem>>($"/api/enrollments?courseId={tk}"))!.Total.Should().Be(0);
        (await minh.GetAsync($"/api/reports/results/courses/{tk}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Báo cáo: chỉ khóa của mình, số liệu khớp báo cáo của QLĐT
        var report = (await lan.GetFromJsonAsync<SelfPacedReport>("/api/reports/self-paced"))!;
        report.Rows.Should().Contain(r => r.CourseId == erp).And.NotContain(r => r.CourseId == tk);
        var row = report.Rows.Single(r => r.CourseId == erp);
        var expected = (await tm.GetFromJsonAsync<DeploymentReport>($"/api/reports/deployment?courseId={erp}"))!.Totals;
        row.Should().Match<SelfPacedRow>(r => r.Total == expected.Total && r.NotStarted == expected.NotStarted && r.InProgress == expected.InProgress
            && r.Completed == expected.Completed && r.Overdue == expected.Overdue && r.CompletionRate == expected.CompletionRate);
        report.Totals.Total.Should().Be(report.Rows.Sum(r => r.Total));
        (await minh.GetFromJsonAsync<SelfPacedReport>("/api/reports/self-paced"))!.Rows.Should().NotContain(r => r.CourseId == erp);
        (await lan.GetFromJsonAsync<CourseResultDetail>($"/api/reports/results/courses/{erp}"))!.Summary.Total.Should().Be(row.Total);
        (await minh.GetAsync($"/api/reports/results/courses/{erp}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await lan.GetAsync($"/api/reports/results/courses/{erp}/export")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Learner_list_counts_match_profile()
    {
        var tm = await host.LoginAsync("qldt");
        var an = (await tm.GetFromJsonAsync<PagedResult<LearnerRow>>("/api/reports/learners?q=nv.an"))!.Items.Single();
        var rows = (await tm.GetFromJsonAsync<PagedResult<EnrollmentListItem>>("/api/enrollments?q=nv.an&pageSize=100"))!.Items
            .Where(e => e.UserId == an.UserId && e.Status is not ("WITHDRAWN" or "CANCELLED")).ToList();
        an.Total.Should().Be(rows.Count);
        an.Completed.Should().Be(rows.Count(e => e.Status == "COMPLETED"));
        an.Overdue.Should().Be(rows.Count(e => e.IsOverdue));
        (await tm.GetFromJsonAsync<PagedResult<LearnerRow>>("/api/reports/learners?has=OVERDUE&pageSize=100"))!
            .Items.Should().NotContain(r => r.Overdue == 0);
        (await (await host.LoginAsync("gv.minh")).GetAsync("/api/reports/learners")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
