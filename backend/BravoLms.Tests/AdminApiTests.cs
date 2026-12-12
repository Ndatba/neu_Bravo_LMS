using System.Net;
using System.Net.Http.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Features.Admin;
using BravoLms.Api.Features.Auth;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>
/// Kiểm thử tích hợp Sprint 1 qua HTTP: phân quyền phía máy chủ (NFR-S03), thu hồi phiên (NFR-S02),
/// chống CSRF (NFR-S08), quản lý tài khoản/vai trò/tổ chức (FR01-04, 06, 07, 08) và nhật ký (FR01-10).
/// </summary>
[Collection("db")]
public class AdminApiTests(DatabaseFixture _, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private const string TempPassword = "Tam@thoi2027";

    private static string Suffix() => Guid.NewGuid().ToString("N")[..6];

    private async Task<UserListItem> CreateUserAsync(HttpClient admin, string[] roles, string? username = null)
    {
        var s = Suffix();
        var res = await admin.PostAsJsonAsync("/api/admin/users", new CreateUserRequest(
            $"T{s}", username ?? $"test.{s}", $"Người thử {s}", $"test.{s}@bravo.test", 1, null, roles, TempPassword));
        res.StatusCode.Should().Be(HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<UserListItem>())!;
    }

    [Fact(DisplayName = "Ngày vào làm: khai khi tạo, sửa, để trống được; ghi nhật ký")]
    public async Task Hire_date_is_saved()
    {
        var admin = await host.LoginAsync("admin");
        var s = Suffix();
        var day = new DateOnly(2026, 11, 2);
        var res = await admin.PostAsJsonAsync("/api/admin/users", new CreateUserRequest(
            $"T{s}", $"test.{s}", $"Người thử {s}", $"test.{s}@bravo.test", 1, null, ["EMP"], TempPassword, day));
        var user = (await res.Content.ReadFromJsonAsync<UserListItem>())!;
        user.HireDate.Should().Be(day);

        async Task<UserListItem> Update(DateOnly? d) => (await (await admin.PutAsJsonAsync($"/api/admin/users/{user.UserId}",
            new UpdateUserRequest(user.EmployeeCode, user.FullName, user.Email, 1, null, d))).Content.ReadFromJsonAsync<UserListItem>())!;
        (await Update(day.AddDays(5))).HireDate.Should().Be(day.AddDays(5));
        (await Update(null)).HireDate.Should().BeNull();
        (await (await admin.GetAsync($"/api/admin/audit-logs?entityType=User&entityId={user.UserId}")).Content.ReadAsStringAsync())
            .Should().Contain("2026-11-07");
    }

    [Fact(DisplayName = "NV gọi API quản trị → 403; chưa đăng nhập → 401")]
    public async Task Admin_api_requires_admin_role()
    {
        var nv = await host.LoginAsync("nv.an");
        (await nv.GetAsync("/api/admin/users")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await nv.GetAsync("/api/admin/audit-logs")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await nv.PostAsJsonAsync("/api/org/positions", new SavePositionRequest("HACK", "Hack"))).StatusCode
            .Should().Be(HttpStatusCode.Forbidden);
        // Đọc danh mục tổ chức thì mọi người dùng đã đăng nhập đều được
        (await nv.GetAsync("/api/org/departments")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await host.NewBrowser().GetAsync("/api/admin/users")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "Lọc danh sách theo từ khóa q hoạt động (tham số q không bị hiểu là tiền tố)")]
    public async Task User_list_filters_bind()
    {
        var admin = await host.LoginAsync("admin");
        var page = await admin.GetFromJsonAsync<PagedResult<UserListItem>>("/api/admin/users?q=nv.binh&pageSize=50");
        page!.Items.Should().ContainSingle().Which.Username.Should().Be("nv.binh");
        var tm = await admin.GetFromJsonAsync<PagedResult<UserListItem>>("/api/admin/users?role=TM&pageSize=50");
        tm!.Items.Should().OnlyContain(u => u.Roles.Contains("TM"));
    }

    [Fact(DisplayName = "Yêu cầu thay đổi dữ liệu thiếu token CSRF bị từ chối")]
    public async Task Mutation_without_csrf_token_is_rejected()
    {
        var raw = host.CreateClient(); // client không gửi header X-XSRF-TOKEN
        var res = await raw.PostAsJsonAsync("/api/auth/login", new { username = "nv.an", password = "x" });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "QTH tạo nhân viên, gán vai trò GV; người dùng mới đăng nhập thấy đúng vai trò")]
    public async Task Admin_creates_user_and_grants_instructor()
    {
        var admin = await host.LoginAsync("admin");
        var created = await CreateUserAsync(admin, ["EMP"]);

        var res = await admin.PutAsJsonAsync($"/api/admin/users/{created.UserId}/roles", new SetRolesRequest(["EMP", "INS"]));
        res.EnsureSuccessStatusCode();

        var me = await (await host.LoginAsync(created.Username, TempPassword)).GetFromJsonAsync<MeResponse>("/api/auth/me");
        me!.Roles.Should().BeEquivalentTo("EMP", "INS");

        var logs = await admin.GetFromJsonAsync<PagedResult<AuditLogItem>>($"/api/admin/audit-logs?entityType=User&entityId={created.UserId}");
        logs!.Items.Select(l => l.Action).Should().Contain(["USER_CREATE", "ROLE_GRANT"]);
    }

    [Fact(DisplayName = "Khóa tài khoản: phiên đang mở bị thu hồi, không đăng nhập lại được; mở khóa thì đăng nhập được")]
    public async Task Locking_revokes_session()
    {
        var admin = await host.LoginAsync("admin");
        var u = await CreateUserAsync(admin, ["EMP"]);
        var session = await host.LoginAsync(u.Username, TempPassword);
        (await session.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await admin.PostAsJsonAsync($"/api/admin/users/{u.UserId}/lock", new LockUserRequest("Nghỉ việc"))).EnsureSuccessStatusCode();

        (await session.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.NewBrowser().LoginAsync(u.Username, TempPassword)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await admin.PostAsync($"/api/admin/users/{u.UserId}/unlock", null)).EnsureSuccessStatusCode();
        (await host.NewBrowser().LoginAsync(u.Username, TempPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "Thu hồi vai trò → phiên cũ hết hiệu lực")]
    public async Task Role_change_revokes_session()
    {
        var admin = await host.LoginAsync("admin");
        var u = await CreateUserAsync(admin, ["EMP", "TM"]);
        var session = await host.LoginAsync(u.Username, TempPassword);

        (await admin.PutAsJsonAsync($"/api/admin/users/{u.UserId}/roles", new SetRolesRequest(["EMP"]))).EnsureSuccessStatusCode();

        (await session.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "QTH không tự khóa, không tự thu hồi vai trò quản trị")]
    public async Task Admin_cannot_lock_or_demote_self()
    {
        var admin = await host.LoginAsync("admin");
        var me = await admin.GetFromJsonAsync<MeResponse>("/api/auth/me");
        (await admin.PostAsJsonAsync($"/api/admin/users/{me!.UserId}/lock", new LockUserRequest(null))).StatusCode
            .Should().Be(HttpStatusCode.BadRequest);
        (await admin.PutAsJsonAsync($"/api/admin/users/{me.UserId}/roles", new SetRolesRequest(["EMP"]))).StatusCode
            .Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "Trùng tên đăng nhập hoặc mật khẩu yếu bị từ chối khi tạo tài khoản")]
    public async Task Create_user_validation()
    {
        var admin = await host.LoginAsync("admin");
        var s = Suffix();
        (await admin.PostAsJsonAsync("/api/admin/users", new CreateUserRequest(
            $"T{s}", "nv.an", "Trùng", $"x.{s}@bravo.test", 1, null, ["EMP"], TempPassword))).StatusCode
            .Should().Be(HttpStatusCode.Conflict);
        (await admin.PostAsJsonAsync("/api/admin/users", new CreateUserRequest(
            $"T{s}", $"weak.{s}", "Yếu", $"w.{s}@bravo.test", 1, null, ["EMP"], "12345678"))).StatusCode
            .Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "Đổi mật khẩu: sai mật khẩu cũ bị từ chối; đổi xong phiên hiện tại vẫn dùng được, mật khẩu cũ hết hiệu lực")]
    public async Task Change_password()
    {
        var admin = await host.LoginAsync("admin");
        var u = await CreateUserAsync(admin, ["EMP"]);
        var session = await host.LoginAsync(u.Username, TempPassword);
        var other = await host.LoginAsync(u.Username, TempPassword); // phiên trên thiết bị khác

        (await session.PostAsJsonAsync("/api/account/change-password", new ChangePasswordRequest("sai-mat-khau", "Moi@2027abc")))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await Task.Delay(1100); // PasswordChangedAt lưu đến giây
        (await session.PostAsJsonAsync("/api/account/change-password", new ChangePasswordRequest(TempPassword, "Moi@2027abc")))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await session.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await other.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.NewBrowser().LoginAsync(u.Username, TempPassword)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.NewBrowser().LoginAsync(u.Username, "Moi@2027abc")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "Cây phòng ban: không cho chọn cấp dưới làm cấp trên; không ngừng phòng còn nhân viên")]
    public async Task Department_tree_rules()
    {
        var admin = await host.LoginAsync("admin");
        var s = Suffix().ToUpperInvariant();
        var parent = await (await admin.PostAsJsonAsync("/api/org/departments", new SaveDepartmentRequest($"P{s}", "Khối thử", null)))
            .Content.ReadFromJsonAsync<DepartmentDto>();
        var child = await (await admin.PostAsJsonAsync("/api/org/departments", new SaveDepartmentRequest($"C{s}", "Phòng con", parent!.DepartmentId)))
            .Content.ReadFromJsonAsync<DepartmentDto>();

        (await admin.PutAsJsonAsync($"/api/org/departments/{parent.DepartmentId}",
            new SaveDepartmentRequest(parent.Code, parent.Name, child!.DepartmentId))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var deps = await admin.GetFromJsonAsync<List<DepartmentDto>>("/api/org/departments");
        var withUsers = deps!.First(d => d.UserCount > 0);
        (await admin.PutAsJsonAsync($"/api/org/departments/{withUsers.DepartmentId}",
            new SaveDepartmentRequest(withUsers.Code, withUsers.Name, withUsers.ParentId, false))).StatusCode
            .Should().Be(HttpStatusCode.BadRequest);
    }
}
