using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using BravoLms.Api.Common;
using BravoLms.Api.Features.Admin;
using BravoLms.Api.Features.Auth;
using BravoLms.Api.Features.Courses;
using BravoLms.Api.Features.Documents;
using BravoLms.Api.Features.Platform;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>
/// Kiểm thử tích hợp Sprint 4: kho tài liệu (FR02-11 → FR02-16), phân quyền tài liệu kể cả qua đường dẫn trực tiếp (AT-12),
/// phiên bản tài liệu không làm thay đổi học liệu đã gắn (AT-11, BR-10), ngừng công bố (BR-11).
/// </summary>
[Collection("db")]
public class DocumentLibraryTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private readonly DatabaseFixture _db = db;

    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    private static async Task<T> Ok<T>(HttpResponseMessage res)
    {
        res.IsSuccessStatusCode.Should().BeTrue(await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task Status(HttpResponseMessage res, HttpStatusCode expected) =>
        res.StatusCode.Should().Be(expected, await res.Content.ReadAsStringAsync());

    private async Task<int> DeptIdAsync(string code)
    {
        var any = await host.LoginAsync("admin");
        var list = await any.GetFromJsonAsync<List<DepartmentDto>>("/api/org/departments");
        return list!.Single(d => d.Code == code).DepartmentId;
    }

    private async Task<int> DocCategoryAsync(HttpClient tm) =>
        (await tm.GetFromJsonAsync<List<CategoryDto>>("/api/categories?type=DOCUMENT"))!.First(c => c.ParentId == null).CategoryId;

    private static MultipartFormDataContent DocForm(string title, int categoryId, string visibility,
        int[]? depts = null, string[]? roles = null, string fileName = "tai-lieu.pdf", string body = "v1", string? keywords = null)
    {
        var c = new MultipartFormDataContent
        {
            { new StringContent(title), "Title" },
            { new StringContent(categoryId.ToString()), "CategoryId" },
            { new StringContent(visibility), "Visibility" },
        };
        if (keywords is not null) c.Add(new StringContent(keywords), "Keywords");
        foreach (var d in depts ?? []) c.Add(new StringContent(d.ToString()), "DepartmentIds");
        foreach (var r in roles ?? []) c.Add(new StringContent(r), "RoleCodes");
        c.Add(FilePart(body), "File", fileName);
        return c;
    }

    private static MultipartFormDataContent VersionForm(string body, string fileName = "ban-moi.pdf", string? note = null)
    {
        var c = new MultipartFormDataContent();
        if (note is not null) c.Add(new StringContent(note), "ChangeNote");
        c.Add(FilePart(body), "File", fileName);
        return c;
    }

    private static ByteArrayContent FilePart(string body)
    {
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes("%PDF-1.4 " + body));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return file;
    }

    private static async Task<string> FileText(HttpResponseMessage res)
    {
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadAsStringAsync())["%PDF-1.4 ".Length..];
    }

    private static Task<PagedResult<DocumentListItem>?> Library(HttpClient c, string q) =>
        c.GetFromJsonAsync<PagedResult<DocumentListItem>>($"/api/documents?q={Uri.EscapeDataString(q)}");

    /// <summary>GV đăng tài liệu, gửi duyệt; QLĐT duyệt (công bố).</summary>
    private async Task<DocumentDetail> PublishAsync(HttpClient gv, MultipartFormDataContent form)
    {
        var doc = await Ok<DocumentDetail>(await gv.PostAsync("/api/documents", form));
        doc.Status.Should().Be("DRAFT");
        doc.Versions.Should().ContainSingle(v => v.VersionNo == 1 && v.Status == "DRAFT");
        await Ok<DocumentDetail>(await gv.PostAsync($"/api/documents/{doc.DocumentId}/submit", null));
        var tm = await host.LoginAsync("qldt");
        return await Ok<DocumentDetail>(await tm.PostAsJsonAsync($"/api/documents/{doc.DocumentId}/approve", new DocumentDecisionRequest(null)));
    }

    /// <summary>QLĐT tạo khóa Self-paced có 1 chương, phân công GV chỉ định; trả (CourseVersionId, ModuleId).</summary>
    private async Task<(int VersionId, int ModuleId)> CourseForAsync(string instructor)
    {
        var tm = await host.LoginAsync("qldt");
        var me = await (await host.LoginAsync(instructor)).GetFromJsonAsync<MeResponse>("/api/auth/me");
        var categories = await tm.GetFromJsonAsync<List<CategoryDto>>("/api/categories?type=COURSE");
        var course = await Ok<CourseDetail>(await tm.PostAsJsonAsync("/api/courses", new CreateCourseRequest(
            $"D-{Suffix()}", "Khóa dùng tài liệu kho", categories![0].CategoryId, "SELF_PACED", null, null, null, 2, 30)));
        await Ok<CourseDetail>(await tm.PutAsJsonAsync($"/api/courses/{course.CourseId}/instructors",
            new SetInstructorsRequest([new InstructorAssignmentItem(me!.UserId, true)])));
        var vid = course.Versions[0].CourseVersionId;
        var module = await Ok<ModuleDto>(await tm.PostAsJsonAsync($"/api/course-versions/{vid}/modules", new SaveModuleRequest("Tài liệu")));
        return (vid, module.ModuleId);
    }

    [Fact(DisplayName = "Demo S4: GV đăng tài liệu cho Phòng Triển khai, QLĐT công bố; phòng khác không thấy, kể cả qua URL (AT-12); GV gắn vào khóa")]
    public async Task Restricted_document_flow()
    {
        var token = Suffix();
        var gvMinh = await host.LoginAsync("gv.minh");
        var tm = await host.LoginAsync("qldt");
        var trienKhai = await DeptIdAsync("PTK");

        var draft = await Ok<DocumentDetail>(await gvMinh.PostAsync("/api/documents",
            DocForm($"Quy trình triển khai ERP {token}", await DocCategoryAsync(tm), "RESTRICTED", depts: [trienKhai],
                keywords: "triển khai, ERP,triển khai")));
        draft.Keywords.Should().Be("triển khai, ERP");
        draft.CanManage.Should().BeTrue();
        draft.CanEditAccess.Should().BeTrue("GV được đề xuất phạm vi khi tài liệu còn Nháp");
        draft.Access.Should().ContainSingle(a => a.DepartmentId == trienKhai);

        // Chưa công bố: nhân viên cùng phòng cũng không thấy
        var nvAn = await host.LoginAsync("nv.an");
        (await Library(nvAn, token))!.Items.Should().BeEmpty();
        await Status(await nvAn.GetAsync($"/api/documents/{draft.DocumentId}"), HttpStatusCode.Forbidden);

        // Gửi duyệt → QLĐT nhận thông báo, thấy trong danh sách chờ duyệt
        var submitted = await Ok<DocumentDetail>(await gvMinh.PostAsync($"/api/documents/{draft.DocumentId}/submit", null));
        submitted.Status.Should().Be("PENDING");
        submitted.CanEditAccess.Should().BeFalse();
        var pending = await tm.GetFromJsonAsync<PagedResult<DocumentListItem>>($"/api/documents/manage?pendingReview=true&q={token}");
        pending!.Items.Should().ContainSingle(d => d.DocumentId == draft.DocumentId && d.OpenVersionStatus == "PENDING");
        var notes = await tm.GetFromJsonAsync<NotificationPage>("/api/notifications");
        notes!.Items.Should().Contain(n => n.Title.Contains(token) && n.Link == $"/documents/{draft.DocumentId}");

        // GV không tự duyệt được
        await Status(await gvMinh.PostAsJsonAsync($"/api/documents/{draft.DocumentId}/approve", new DocumentDecisionRequest(null)),
            HttpStatusCode.Forbidden);
        var published = await Ok<DocumentDetail>(await tm.PostAsJsonAsync($"/api/documents/{draft.DocumentId}/approve",
            new DocumentDecisionRequest("Đạt")));
        published.Status.Should().Be("PUBLISHED");
        published.Versions.Should().ContainSingle(v => v.IsCurrent && v.Status == "APPROVED");

        // NV Phòng Triển khai: thấy trong kho (tìm không dấu), xem và tải được
        var found = await Library(nvAn, $"quy trinh trien khai {token}");
        found!.Items.Should().ContainSingle(d => d.DocumentId == draft.DocumentId && d.CurrentVersionNo == 1);
        var forViewer = await Ok<DocumentDetail>(await nvAn.GetAsync($"/api/documents/{draft.DocumentId}"));
        forViewer.CanManage.Should().BeFalse();
        forViewer.Access.Should().BeEmpty("người xem không cần biết danh sách phạm vi");
        (await FileText(await nvAn.GetAsync($"/api/documents/{draft.DocumentId}/file"))).Should().Be("v1");
        var download = await nvAn.GetAsync($"/api/documents/{draft.DocumentId}/file?download=true");
        download.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");

        // NV Phòng Lập trình: không thấy trong kho, chi tiết và tệp đều bị từ chối (AT-12)
        var nvChi = await host.LoginAsync("nv.chi");
        (await Library(nvChi, token))!.Items.Should().BeEmpty();
        await Status(await nvChi.GetAsync($"/api/documents/{draft.DocumentId}"), HttpStatusCode.Forbidden);
        await Status(await nvChi.GetAsync($"/api/documents/{draft.DocumentId}/file"), HttpStatusCode.Forbidden);
        await Status(await nvChi.GetAsync($"/api/documents/{draft.DocumentId}/file?versionId={published.CurrentVersionId}"),
            HttpStatusCode.Forbidden);

        // FR02-16: GV người tạo chọn được tài liệu cho khóa mình phụ trách; GV khác phòng không thấy, không gắn được
        var options = await gvMinh.GetFromJsonAsync<List<LibraryDocumentOption>>("/api/course-versions/library-documents");
        options.Should().Contain(o => o.DocumentVersionId == published.CurrentVersionId);
        var (_, moduleId) = await CourseForAsync("gv.minh");
        var activity = await Ok<ActivityDto>(await gvMinh.PostAsJsonAsync($"/api/modules/{moduleId}/activities",
            new SaveActivityRequest("Đọc quy trình", null, "DOCUMENT", DocumentVersionId: published.CurrentVersionId, RequireReadConfirm: true)));
        activity.DocumentVersionId.Should().Be(published.CurrentVersionId);
        (await FileText(await gvMinh.GetAsync($"/api/activities/{activity.ActivityId}/content"))).Should().Be("v1");

        var gvLan = await host.LoginAsync("gv.lan");
        (await gvLan.GetFromJsonAsync<List<LibraryDocumentOption>>("/api/course-versions/library-documents"))
            .Should().NotContain(o => o.DocumentVersionId == published.CurrentVersionId);
        var (_, lanModule) = await CourseForAsync("gv.lan");
        await Status(await gvLan.PostAsJsonAsync($"/api/modules/{lanModule}/activities",
            new SaveActivityRequest("Lấy tài liệu không được xem", null, "DOCUMENT", DocumentVersionId: published.CurrentVersionId)),
            HttpStatusCode.BadRequest);

        // Lịch sử từ AuditLogs
        var history = await tm.GetFromJsonAsync<List<DocumentHistoryItem>>($"/api/documents/{draft.DocumentId}/history");
        history!.Select(h => h.Action).Should().ContainInOrder("DOC_PUBLISH", "DOC_APPROVE", "DOC_SUBMIT", "DOC_CREATE");
    }

    [Fact(DisplayName = "QLĐT đăng ngay tài liệu của mình, không qua gửi duyệt; GV không được")]
    public async Task Manager_publishes_document_now()
    {
        var token = Suffix();
        var tm = await host.LoginAsync("qldt");
        var gv = await host.LoginAsync("gv.minh");
        var cat = await DocCategoryAsync(tm);
        var d = await Ok<DocumentDetail>(await tm.PostAsync("/api/documents", DocForm($"Quy chế {token}", cat, "ALL")));
        var now = await Ok<DocumentDetail>(await tm.PostAsync($"/api/documents/{d.DocumentId}/publish-now", null));
        now.Status.Should().Be("PUBLISHED");
        now.Versions.Should().ContainSingle(v => v.IsCurrent && v.Status == "APPROVED");
        (await Library(await host.LoginAsync("nv.chi"), token))!.Items.Should().ContainSingle(x => x.DocumentId == d.DocumentId);
        (await tm.GetFromJsonAsync<List<DocumentHistoryItem>>($"/api/documents/{d.DocumentId}/history"))!
            .Should().Contain(h => h.Action == "DOC_APPROVE" && h.Note!.Contains("đăng ngay")).And.NotContain(h => h.Action == "DOC_SUBMIT");
        await Status(await tm.PostAsync($"/api/documents/{d.DocumentId}/publish-now", null), HttpStatusCode.Conflict);

        var mine = await Ok<DocumentDetail>(await gv.PostAsync("/api/documents", DocForm($"Ghi chú {token}", cat, "ALL")));
        await Status(await gv.PostAsync($"/api/documents/{mine.DocumentId}/publish-now", null), HttpStatusCode.Forbidden);
        await Ok<DocumentDetail>(await gv.PostAsync($"/api/documents/{mine.DocumentId}/submit", null));
        await Status(await tm.PostAsync($"/api/documents/{mine.DocumentId}/publish-now", null), HttpStatusCode.Conflict);
    }

    [Fact(DisplayName = "Phiên bản tài liệu: trả về, thay tệp, duyệt bản 2; hoạt động đã gắn bản 1 không đổi (AT-11)")]
    public async Task Document_versions_keep_history()
    {
        var token = Suffix();
        var gv = await host.LoginAsync("gv.minh");
        var tm = await host.LoginAsync("qldt");
        var doc = await PublishAsync(gv, DocForm($"Hướng dẫn nhập kho {token}", await DocCategoryAsync(tm), "ALL"));
        var v1 = doc.CurrentVersionId!.Value;

        var (courseVersionId, moduleId) = await CourseForAsync("gv.minh");
        var activity = await Ok<ActivityDto>(await gv.PostAsJsonAsync($"/api/modules/{moduleId}/activities",
            new SaveActivityRequest("Đọc hướng dẫn", null, "DOCUMENT", DocumentVersionId: v1)));

        // Bản 2 ở Nháp: người xem vẫn nhận bản 1, không tải được bản 2
        var v2Draft = await Ok<DocumentDetail>(await gv.PostAsync($"/api/documents/{doc.DocumentId}/versions",
            VersionForm("v2-a", note: "Bổ sung bước kiểm đếm")));
        var v2 = v2Draft.Versions.Single(v => v.VersionNo == 2);
        v2.Status.Should().Be("DRAFT");
        v2Draft.Status.Should().Be("PUBLISHED", "tài liệu đang công bố vẫn công bố bản 1");
        var nv = await host.LoginAsync("nv.chi");
        (await FileText(await nv.GetAsync($"/api/documents/{doc.DocumentId}/file"))).Should().Be("v1");
        await Status(await nv.GetAsync($"/api/documents/{doc.DocumentId}/file?versionId={v2.DocumentVersionId}"), HttpStatusCode.Forbidden);
        (await FileText(await gv.GetAsync($"/api/documents/{doc.DocumentId}/file?versionId={v2.DocumentVersionId}"))).Should().Be("v2-a");

        // Gửi duyệt; trong lúc chờ duyệt không tải tệp mới; trả về bắt buộc có phản hồi
        await Ok<DocumentDetail>(await gv.PostAsync($"/api/documents/{doc.DocumentId}/submit", null));
        await Status(await gv.PostAsync($"/api/documents/{doc.DocumentId}/versions", VersionForm("x")), HttpStatusCode.Conflict);
        await Status(await tm.PostAsJsonAsync($"/api/documents/{doc.DocumentId}/return", new DocumentDecisionRequest(" ")),
            HttpStatusCode.BadRequest);
        var returned = await Ok<DocumentDetail>(await tm.PostAsJsonAsync($"/api/documents/{doc.DocumentId}/return",
            new DocumentDecisionRequest("Thiếu ảnh minh họa")));
        returned.Versions.Single(v => v.VersionNo == 2).Should().Match<DocumentVersionDto>(v => v.Status == "REJECTED" && v.ReviewNote == "Thiếu ảnh minh họa");
        returned.Status.Should().Be("PUBLISHED");

        // Thay tệp: vẫn là bản 2 (không tạo bản 3), về Nháp, giữ phản hồi tới khi gửi lại
        var replaced = await Ok<DocumentDetail>(await gv.PostAsync($"/api/documents/{doc.DocumentId}/versions", VersionForm("v2-b")));
        replaced.Versions.Select(v => v.VersionNo).Should().Equal(2, 1);
        replaced.Versions[0].Should().Match<DocumentVersionDto>(v => v.Status == "DRAFT" && v.ReviewNote == "Thiếu ảnh minh họa");
        await Ok<DocumentDetail>(await gv.PostAsync($"/api/documents/{doc.DocumentId}/submit", null));
        var approved = await Ok<DocumentDetail>(await tm.PostAsJsonAsync($"/api/documents/{doc.DocumentId}/approve", new DocumentDecisionRequest(null)));
        approved.CurrentVersionId.Should().Be(v2.DocumentVersionId);
        approved.Versions.Should().OnlyContain(v => v.Status == "APPROVED");
        approved.Versions.Single(v => v.VersionNo == 1).UsageCount.Should().Be(1);

        // Người xem nhận bản 2; hoạt động khóa đào tạo vẫn trỏ bản 1
        (await FileText(await nv.GetAsync($"/api/documents/{doc.DocumentId}/file"))).Should().Be("v2-b");
        (await FileText(await gv.GetAsync($"/api/activities/{activity.ActivityId}/content"))).Should().Be("v1");
        var outline = await gv.GetFromJsonAsync<VersionOutline>($"/api/course-versions/{courseVersionId}/outline");
        outline!.Modules.SelectMany(m => m.Activities).Single().Should()
            .Match<ActivityDto>(a => a.DocumentVersionId == v1 && a.DocumentTitle!.EndsWith("(bản 1)"));

        // Sửa hoạt động giữ nguyên bản 1 vẫn được (không bắt buộc chuyển sang bản hiện hành)
        await Ok<ActivityDto>(await gv.PutAsJsonAsync($"/api/activities/{activity.ActivityId}",
            new SaveActivityRequest("Đọc hướng dẫn (bản cũ)", null, "DOCUMENT", DocumentVersionId: v1)));
    }

    [Fact(DisplayName = "Phân quyền thao tác: NV không đăng, GV không sửa tài liệu người khác, GV không đổi phạm vi sau khi gửi duyệt")]
    public async Task Document_management_permissions()
    {
        var token = Suffix();
        var tm = await host.LoginAsync("qldt");
        var category = await DocCategoryAsync(tm);
        await Status(await (await host.LoginAsync("nv.an")).PostAsync("/api/documents", DocForm("NV đăng", category, "ALL")),
            HttpStatusCode.Forbidden);

        var gvMinh = await host.LoginAsync("gv.minh");
        await Status(await gvMinh.PostAsync("/api/documents", DocForm("Thiếu phạm vi", category, "RESTRICTED")), HttpStatusCode.BadRequest);
        await Status(await gvMinh.PostAsync("/api/documents", DocForm("Sai loại tệp", category, "ALL", fileName: "virus.exe")),
            HttpStatusCode.BadRequest);

        var doc = await PublishAsync(gvMinh, DocForm($"Biểu mẫu nghiệm thu {token}", category, "ALL"));
        var gvLan = await host.LoginAsync("gv.lan");
        await Status(await gvLan.PutAsJsonAsync($"/api/documents/{doc.DocumentId}",
            new UpdateDocumentRequest("Đổi tên", null, null, category)), HttpStatusCode.Forbidden);
        await Status(await gvLan.PostAsync($"/api/documents/{doc.DocumentId}/versions", VersionForm("x")), HttpStatusCode.Forbidden);
        (await gvLan.GetFromJsonAsync<PagedResult<DocumentListItem>>($"/api/documents/manage?q={token}"))!.Items.Should().BeEmpty();

        // Người tạo sửa được thông tin nhưng không đổi phạm vi sau khi đã công bố; QLĐT đổi được
        var renamed = await Ok<DocumentDetail>(await gvMinh.PutAsJsonAsync($"/api/documents/{doc.DocumentId}",
            new UpdateDocumentRequest($"Biểu mẫu nghiệm thu dự án {token}", "Mẫu biên bản", "nghiệm thu", category)));
        renamed.Title.Should().Contain("dự án");
        var trienKhai = await DeptIdAsync("PTK");
        await Status(await gvMinh.PutAsJsonAsync($"/api/documents/{doc.DocumentId}/access",
            new SetDocumentAccessRequest("RESTRICTED", [trienKhai], [])), HttpStatusCode.Forbidden);
        var restricted = await Ok<DocumentDetail>(await tm.PutAsJsonAsync($"/api/documents/{doc.DocumentId}/access",
            new SetDocumentAccessRequest("RESTRICTED", [trienKhai, trienKhai], ["INS"])));
        restricted.Access.Should().HaveCount(2);
        // Đặt lại cùng giá trị không vướng unique có lọc
        await Ok<DocumentDetail>(await tm.PutAsJsonAsync($"/api/documents/{doc.DocumentId}/access",
            new SetDocumentAccessRequest("RESTRICTED", [trienKhai], ["INS"])));
        // gv.lan (vai trò GV) giờ xem được nhờ vai trò; nv.chi (Lập trình, NV) thì không
        (await Library(gvLan, token))!.Items.Should().ContainSingle();
        (await Library(await host.LoginAsync("nv.chi"), token))!.Items.Should().BeEmpty();
    }

    [Fact(DisplayName = "Ngừng công bố: biến mất khỏi kho, người quản lý vẫn xem; công bố lại (BR-11)")]
    public async Task Unpublish_and_republish()
    {
        var token = Suffix();
        var gv = await host.LoginAsync("gv.minh");
        var tm = await host.LoginAsync("qldt");
        var doc = await PublishAsync(gv, DocForm($"Quy định bảo mật {token}", await DocCategoryAsync(tm), "ALL"));
        var nv = await host.LoginAsync("nv.binh");
        (await Library(nv, token))!.Items.Should().ContainSingle();

        await Status(await tm.PostAsJsonAsync($"/api/documents/{doc.DocumentId}/unpublish", new { reason = "" }), HttpStatusCode.BadRequest);
        var off = await Ok<DocumentDetail>(await tm.PostAsJsonAsync($"/api/documents/{doc.DocumentId}/unpublish",
            new UnpublishDocumentRequest("Đã thay bằng quy định mới")));
        off.Status.Should().Be("UNPUBLISHED");
        (await Library(nv, token))!.Items.Should().BeEmpty();
        await Status(await nv.GetAsync($"/api/documents/{doc.DocumentId}/file"), HttpStatusCode.Forbidden);
        (await Ok<DocumentDetail>(await gv.GetAsync($"/api/documents/{doc.DocumentId}"))).CanManage.Should().BeTrue();
        // Không gắn mới được tài liệu đã ngừng công bố
        (await gv.GetFromJsonAsync<List<LibraryDocumentOption>>("/api/course-versions/library-documents"))
            .Should().NotContain(o => o.DocumentVersionId == doc.CurrentVersionId);

        // Bản mới được duyệt khi đang ngừng công bố: vẫn ngừng công bố tới khi QLĐT công bố lại
        await Ok<DocumentDetail>(await gv.PostAsync($"/api/documents/{doc.DocumentId}/versions", VersionForm("v2")));
        await Ok<DocumentDetail>(await gv.PostAsync($"/api/documents/{doc.DocumentId}/submit", null));
        (await Ok<DocumentDetail>(await tm.PostAsJsonAsync($"/api/documents/{doc.DocumentId}/approve", new DocumentDecisionRequest(null))))
            .Status.Should().Be("UNPUBLISHED");
        await Status(await gv.PostAsync($"/api/documents/{doc.DocumentId}/republish", null), HttpStatusCode.Forbidden);
        (await Ok<DocumentDetail>(await tm.PostAsync($"/api/documents/{doc.DocumentId}/republish", null))).Status.Should().Be("PUBLISHED");
        (await FileText(await nv.GetAsync($"/api/documents/{doc.DocumentId}/file"))).Should().Be("v2");
    }

    [Fact(DisplayName = "Tra cứu: nhiều từ, không phân biệt dấu; lọc danh mục gồm danh mục con (FR02-14)")]
    public async Task Search_and_category_filter()
    {
        var token = Suffix();
        var tm = await host.LoginAsync("qldt");
        var root = await DocCategoryAsync(tm);
        var child = await Ok<CategoryDto>(await tm.PostAsJsonAsync("/api/categories",
            new SaveCategoryRequest("DOCUMENT", root, $"Kho vận {token}")));
        var gv = await host.LoginAsync("gv.minh");
        var doc = await PublishAsync(gv, DocForm($"Hướng dẫn kiểm kê cuối kỳ {token}", child.CategoryId, "ALL", keywords: "đối soát, tồn kho"));

        var nv = await host.LoginAsync("nv.chi");
        (await Library(nv, $"KIEM KE {token}"))!.Items.Should().ContainSingle(d => d.DocumentId == doc.DocumentId);
        (await Library(nv, $"doi soat {token}"))!.Items.Should().ContainSingle("tìm cả trong từ khóa");
        (await Library(nv, $"kiểm kê {token} khôngcó"))!.Items.Should().BeEmpty("mọi từ phải khớp");

        var byParent = await nv.GetFromJsonAsync<PagedResult<DocumentListItem>>($"/api/documents?categoryId={root}&q={token}");
        byParent!.Items.Should().ContainSingle(d => d.CategoryName == child.Name);
        var otherCategory = await Ok<CategoryDto>(await tm.PostAsJsonAsync("/api/categories",
            new SaveCategoryRequest("DOCUMENT", null, $"Khác {token}")));
        (await nv.GetFromJsonAsync<PagedResult<DocumentListItem>>($"/api/documents?categoryId={otherCategory.CategoryId}&q={token}"))!
            .Items.Should().BeEmpty();
    }
}
