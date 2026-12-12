using System.Net;
using System.Net.Http.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Features.Auth;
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
