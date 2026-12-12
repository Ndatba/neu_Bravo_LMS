using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using BravoLms.Api.Common;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Data.Seed;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Admin;
using BravoLms.Api.Features.Forum;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BravoLms.Tests;

/// <summary>
/// Tự kiểm tra bảo mật (Sprint 12): phân quyền mọi endpoint (NFR-S03), sửa ID trên URL (NFR-S04, AT-10, AT-12),
/// chèn script và chuỗi SQL (NFR-S06), tệp đổi đuôi (NFR-S07), thiếu token CSRF (NFR-S08), header bảo mật,
/// tạo quản trị viên đầu tiên khi triển khai. Bảng tổng hợp: <c>docs/ket-qua-kiem-thu.md</c>.
/// </summary>
[Collection("db")]
public class SecurityTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    /// <summary>Endpoint cố ý cho gọi khi chưa đăng nhập. Thêm vào đây phải có lý do.</summary>
    private static readonly string[] Anonymous = ["GET api/auth/csrf", "POST api/auth/login", "GET api/health"];

    private record Endpoint(string Method, string Pattern, bool AllowAnonymous, string[][] RoleSets, bool Multipart)
    {
        public string Name => $"{Method} {Pattern}";

        /// <summary>URL thật với mọi tham số đường dẫn = 1 (hoặc GUID).</summary>
        public string Url => "/" + Regex.Replace(Pattern, @"\{(\w+):?(\w*)[^}]*\}", m => m.Groups[2].Value == "guid" ? Guid.Empty.ToString() : "1");
    }

    private List<Endpoint> Endpoints() => host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
        .Where(e => e.RoutePattern.RawText is { } t && t.StartsWith("api/")) // bỏ "/api/{**rest}" (404) và trang giao diện
        .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Select(m => new Endpoint(m, e.RoutePattern.RawText!,
            e.Metadata.GetMetadata<IAllowAnonymous>() is not null,
            e.Metadata.GetOrderedMetadata<IAuthorizeData>().Where(a => a.Roles is not null).Select(a => a.Roles!.Split(',')).ToArray(),
            e.Metadata.GetMetadata<ConsumesAttribute>()?.ContentTypes.Any(t => t.StartsWith("multipart/")) == true)))
        .ToList();

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string url, bool multipart = false)
    {
        var req = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is not ("GET" or "DELETE"))
            req.Content = multipart ? new MultipartFormDataContent { { new StringContent(""), "x" } } : JsonContent.Create(new { });
        return await client.SendAsync(req);
    }

    [Fact(DisplayName = "Mọi endpoint /api đều bắt đăng nhập, trừ danh sách cho phép (NFR-S03)")]
    public async Task Every_endpoint_requires_login()
    {
        var all = Endpoints();
        all.Count.Should().BeGreaterThan(120, "phải quét được toàn bộ API");
        all.Where(e => e.AllowAnonymous).Select(e => e.Name).Should().BeEquivalentTo(Anonymous);

        var guest = host.NewBrowser();
        await guest.GetAsync("/api/auth/csrf"); // có token CSRF hợp lệ, chỉ thiếu đăng nhập
        var open = new List<string>();
        foreach (var e in all.Where(e => !e.AllowAnonymous))
        {
            var res = await SendAsync(guest, e.Method, e.Url, e.Multipart);
            if (res.StatusCode != HttpStatusCode.Unauthorized) open.Add($"{e.Name} → {(int)res.StatusCode}");
        }
        open.Should().BeEmpty();
    }

    [Fact(DisplayName = "Nhân viên gọi mọi endpoint dành riêng vai trò khác → 403 (NFR-S03)")]
    public async Task Employee_is_forbidden_on_every_role_restricted_endpoint()
    {
        var restricted = Endpoints().Where(e => e.RoleSets.Any(set => !set.Contains(RoleCodes.Employee))).ToList();
        restricted.Count.Should().BeGreaterThan(60);
        var nv = await host.LoginAsync("nv.an");
        var open = new List<string>();
        foreach (var e in restricted)
        {
            var res = await SendAsync(nv, e.Method, e.Url, e.Multipart);
            if (res.StatusCode != HttpStatusCode.Forbidden) open.Add($"{e.Name} → {(int)res.StatusCode}");
        }
        open.Should().BeEmpty();
    }

    [Fact(DisplayName = "Sửa ID trên URL: NV không mở được ghi danh, bài nộp, hồ sơ, lớp, diễn đàn, tài liệu, thông báo của người khác (NFR-S04)")]
    public async Task Changing_ids_does_not_expose_other_peoples_data()
    {
        int enrollment, activity, documentId, classId, courseId, topicId, anId;
        long notificationId;
        await using (var ctx = db.CreateContext())
        {
            var an = await ctx.Users.SingleAsync(u => u.Username == "nv.an");
            anId = an.UserId;
            var erp = await ctx.Enrollments.Where(x => x.UserId == anId && x.ClassId == null).OrderBy(x => x.EnrollmentId).FirstAsync();
            enrollment = erp.EnrollmentId;
            activity = await ctx.LearningActivities.Where(a => a.CourseVersionId == erp.CourseVersionId).Select(a => a.ActivityId).FirstAsync();
            documentId = await ctx.Documents.Where(d => d.Visibility == Visibility.Restricted && d.Title == "Quy trình triển khai dự án ERP")
                .Select(d => d.DocumentId).SingleAsync();
            var topic = await ctx.ForumPosts.Where(p => p.ClassId != null && p.ParentPostId == null).OrderBy(p => p.PostId).FirstAsync();
            (topicId, classId, courseId) = (topic.PostId, topic.ClassId!.Value, topic.CourseId);
            var n = new Notification { UserId = anId, Type = "SCHEDULE", Title = "Thông báo riêng của An" };
            ctx.Notifications.Add(n);
            await ctx.SaveChangesAsync();
            notificationId = n.NotificationId;
        }

        var chi = await host.LoginAsync("nv.chi"); // phòng khác, không học lớp TK-201-2027-01
        var attempts = new (string Method, string Url)[]
        {
            ("GET", $"/api/learn/{enrollment}"),
            ("POST", $"/api/learn/{enrollment}/activities/{activity}/open"),
            ("POST", $"/api/learn/{enrollment}/activities/{activity}/confirm-read"),
            ("GET", $"/api/learn/{enrollment}/activities/{activity}/quiz"),
            ("POST", $"/api/learn/{enrollment}/activities/{activity}/quiz/attempts"),
            ("GET", $"/api/learn/{enrollment}/activities/{activity}/submissions"),
            ("GET", $"/api/reports/learners/{anId}/profile"),
            ("GET", $"/api/reports/learners/{anId}/profile/export"),
            ("GET", $"/api/classes/{classId}"),
            ("GET", $"/api/forum/topics?courseId={courseId}&classId={classId}"),
            ("GET", $"/api/forum/topics/{topicId}"),
            ("GET", $"/api/documents/{documentId}"),
            ("GET", $"/api/documents/{documentId}/file"),
            ("POST", $"/api/notifications/{notificationId}/read"),
        };
        foreach (var (method, url) in attempts)
        {
            var res = await SendAsync(chi, method, url);
            var body = await res.Content.ReadAsStringAsync();
            ((int)res.StatusCode).Should().BeOneOf([403, 404], $"{method} {url}: {body}");
            body.Should().NotContain("Phạm Minh An").And.NotContain("Thông báo riêng");
        }

        await using (var ctx = db.CreateContext())
            (await ctx.Notifications.SingleAsync(x => x.NotificationId == notificationId)).ReadAt.Should().BeNull();
        // Đối chứng: chính chủ mở được, nên các lần từ chối ở trên là do quyền chứ không do URL sai
        var owner = await host.LoginAsync("nv.an");
        foreach (var url in new[] { $"/api/learn/{enrollment}", $"/api/forum/topics/{topicId}", $"/api/documents/{documentId}" })
            (await owner.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.OK, url);
    }

    [Fact(DisplayName = "Chèn script vào diễn đàn: lưu nguyên văn, trả về dạng JSON, không bao giờ là HTML (NFR-S06)")]
    public async Task Script_in_forum_is_returned_as_plain_json_text()
    {
        const string script = "<script>alert('xss')</script><img src=x onerror=alert(1)>";
        int courseId, classId;
        await using (var ctx = db.CreateContext())
        {
            var c = await ctx.Classes.Where(x => x.Code == "TK-201-2027-01").Select(x => new { x.ClassId, x.CourseVersionId }).SingleAsync();
            classId = c.ClassId;
            courseId = await ctx.CourseVersions.Where(v => v.CourseVersionId == c.CourseVersionId).Select(v => v.CourseId).SingleAsync();
        }
        var nv = await host.LoginAsync("nv.an");
        var res = await nv.PostAsync("/api/forum/topics", new MultipartFormDataContent
        {
            { new StringContent(courseId.ToString()), "courseId" }, { new StringContent(classId.ToString()), "classId" },
            { new StringContent("Thử " + script), "title" }, { new StringContent(script), "content" },
        });
        var raw = await res.Content.ReadAsStringAsync();
        res.IsSuccessStatusCode.Should().BeTrue(raw);
        res.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        res.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff"); // trình duyệt không được đoán thành HTML
        JsonSerializer.Deserialize<TopicDetail>(raw, new JsonSerializerOptions(JsonSerializerDefaults.Web))!.Topic.Content.Should().Be(script, "nội dung không bị mất, giao diện hiện dạng chữ");
    }

    [Fact(DisplayName = "Chuỗi SQL trong ô tìm kiếm chỉ là chữ để tìm (NFR-S06)")]
    public async Task Sql_in_search_is_treated_as_text()
    {
        var admin = await host.LoginAsync("admin");
        foreach (var q in new[] { "' OR 1=1 --", "'; DROP TABLE Users; --", "%", "_", "[a-z]" })
        {
            var e = Uri.EscapeDataString(q);
            var users = await admin.GetFromJsonAsync<PagedResult<UserListItem>>($"/api/admin/users?q={e}&pageSize=50");
            users!.Items.Should().BeEmpty($"không tài khoản nào chứa chuỗi {q}");
        }
        var nv = await host.LoginAsync("nv.an");
        (await nv.GetAsync("/api/documents?q=" + Uri.EscapeDataString("' OR 1=1 --"))).StatusCode.Should().Be(HttpStatusCode.OK);
        await using var ctx = db.CreateContext();
        (await ctx.Users.CountAsync()).Should().BeGreaterThan(0);
    }

    [Fact(DisplayName = "Tệp .exe đổi đuôi .pdf bị từ chối; tên tệp có đường dẫn không thoát thư mục lưu (NFR-S07)")]
    public async Task Renamed_exe_upload_is_rejected()
    {
        var tm = await host.LoginAsync("qldt");
        int category;
        await using (var ctx = db.CreateContext())
            category = await ctx.Categories.Where(c => c.CategoryType == CategoryTypes.Document).Select(c => c.CategoryId).FirstAsync();

        async Task<HttpResponseMessage> Upload(string fileName, byte[] bytes)
        {
            var file = new ByteArrayContent(bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf"); // kẻ gửi tự khai kiểu nội dung
            return await tm.PostAsync("/api/documents", new MultipartFormDataContent
            {
                { new StringContent(category.ToString()), "categoryId" }, { new StringContent($"Tệp thử {Guid.NewGuid():N}"), "title" },
                { new StringContent("ALL"), "visibility" }, { file, "file", fileName },
            });
        }

        var exe = await Upload("bao-cao.pdf", [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0]);
        exe.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await exe.Content.ReadAsStringAsync()).Should().Contain("FILE_CONTENT_INVALID");
        (await Upload("bao-cao.pdf.exe", TestFiles.Pdf())).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var traversal = await Upload("../../../evil.pdf", TestFiles.Pdf("x"));
        traversal.IsSuccessStatusCode.Should().BeTrue(await traversal.Content.ReadAsStringAsync());
        await using (var ctx = db.CreateContext())
        {
            var v = await ctx.DocumentVersions.OrderByDescending(x => x.DocumentVersionId).FirstAsync();
            v.FileName.Should().Be("evil.pdf");
            v.FilePath.Should().NotContain("..").And.NotContain("evil");
        }
        var storage = host.Services.GetRequiredService<FileStorage>();
        storage.Invoking(s => s.Resolve("../appsettings.json")).Should().Throw<BusinessException>();
        storage.Invoking(s => s.Resolve(@"C:\Windows\win.ini")).Should().Throw<BusinessException>();
        storage.Invoking(s => s.Resolve(@"courses\..\..\appsettings.json")).Should().Throw<BusinessException>();
        storage.Invoking(s => s.Resolve("/etc/passwd")).Should().Throw<BusinessException>();
    }

    [Fact(DisplayName = "Đã đăng nhập nhưng thiếu token CSRF → 400 ANTIFORGERY, dữ liệu không đổi (NFR-S08)")]
    public async Task Logged_in_mutation_without_token_is_rejected()
    {
        var nv = await host.LoginAsync("nv.binh");
        var login = await host.NewBrowser().LoginAsync("nv.binh", DevSeeder.DemoPassword);
        // Dựng lại yêu cầu như một trang lạ gửi: có cookie phiên nhưng không có header token
        var cookies = login.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]);
        var raw = host.Server.CreateClient();
        raw.DefaultRequestHeaders.Add("Cookie", string.Join("; ", cookies));
        (await raw.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK, "cookie phiên hợp lệ");

        var before = await nv.GetFromJsonAsync<JsonElement>("/api/notifications/unread-count");
        var res = await raw.PostAsync("/api/notifications/read-all", null);
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.Content.ReadAsStringAsync()).Should().Contain("ANTIFORGERY");
        (await nv.GetFromJsonAsync<JsonElement>("/api/notifications/unread-count")).GetRawText().Should().Be(before.GetRawText());

        var auth = login.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("bravolms.auth="));
        auth.ToLowerInvariant().Should().Contain("httponly").And.Contain("samesite=strict");
    }

    [Fact(DisplayName = "Header bảo mật có ở mọi phản hồi; đường dẫn API không tồn tại trả 404; lỗi đăng nhập không lộ tài khoản có tồn tại hay không")]
    public async Task Security_headers_and_error_shape()
    {
        var guest = host.NewBrowser();
        var health = await guest.GetAsync("/api/health");
        health.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        health.Headers.GetValues("X-Frame-Options").Should().Equal("SAMEORIGIN");
        health.Headers.Contains("Content-Security-Policy").Should().BeFalse("CSP chỉ gắn cho trang giao diện");
        (await guest.GetAsync("/")).Headers.GetValues("Content-Security-Policy").Single().Should().Contain("script-src 'self'");
        (await guest.GetAsync("/api/khong-ton-tai")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var unknown = await guest.LoginAsync("khong.co.that", "Sai@12345");
        var wrong = await guest.LoginAsync("nv.chi", "Sai@12345");
        unknown.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        wrong.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        static string? Detail(string json) => JsonDocument.Parse(json).RootElement.GetProperty("detail").GetString();
        Detail(await unknown.Content.ReadAsStringAsync()).Should().Be(Detail(await wrong.Content.ReadAsStringAsync()));
        (await guest.LoginAsync("nv.chi", DevSeeder.DemoPassword)).EnsureSuccessStatusCode(); // xóa bộ đếm sai
    }

    [Fact(DisplayName = "Triển khai: tạo QTH đầu tiên chỉ khi chưa có QTH và mật khẩu đủ mạnh")]
    public async Task First_admin_bootstrap()
    {
        await using var ctx = db.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync(); // không commit → CSDL kiểm thử giữ nguyên
        var hasher = new PasswordHasher<User>();
        (await DeployCommands.CreateFirstAdminAsync(ctx, hasher, "root", "root@bravo.test", "Manh@2027x")).Should().Contain("đã có");

        await ctx.UserRoles.Where(r => r.RoleCode == RoleCodes.Admin).ExecuteDeleteAsync();
        (await DeployCommands.CreateFirstAdminAsync(ctx, hasher, "root", "root@bravo.test", "")).Should().NotBeNull();
        (await DeployCommands.CreateFirstAdminAsync(ctx, hasher, "root", "root@bravo.test", "Manh@2027x")).Should().BeNull();
        var created = await ctx.Users.Include(u => u.Roles).SingleAsync(u => u.Username == "root");
        created.Roles.Should().ContainSingle(r => r.RoleCode == RoleCodes.Admin);
        created.PasswordHash.Should().NotContain("Manh@2027x");
    }
}
