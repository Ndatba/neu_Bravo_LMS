using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Auth;
using BravoLms.Api.Features.Courses;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Tests;

/// <summary>Kiểm thử tích hợp Sprint 2: soạn khóa đào tạo (FR02-01 → FR02-06) và phạm vi GV (BR-05, NFR-S03/S04).</summary>
[Collection("db")]
public class CourseAuthoringTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private readonly DatabaseFixture _db = db; // bảo đảm CSDL kiểm thử đã khởi tạo trước khi chạy API

    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    private static async Task<T> Ok<T>(HttpResponseMessage res)
    {
        res.IsSuccessStatusCode.Should().BeTrue(await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<int> UserIdAsync(string username) =>
        (await (await host.LoginAsync(username)).GetFromJsonAsync<MeResponse>("/api/auth/me"))!.UserId;

    /// <summary>QLĐT tạo khóa và phân công gv.lan làm GV chính.</summary>
    private async Task<(CourseDetail Course, int VersionId)> CreateCourseAsync(string mode = "SELF_PACED")
    {
        var tm = await host.LoginAsync("qldt");
        var categories = await tm.GetFromJsonAsync<List<CategoryDto>>("/api/categories?type=COURSE");
        var course = await Ok<CourseDetail>(await tm.PostAsJsonAsync("/api/courses", new CreateCourseRequest(
            $"T-{Suffix()}", "ERP cơ bản (test)", categories![0].CategoryId, mode, null, null, null, 4, 30)));
        course.Versions.Should().ContainSingle(v => v.VersionNo == 1 && v.Status == "DRAFT");

        course = await Ok<CourseDetail>(await tm.PutAsJsonAsync($"/api/courses/{course.CourseId}/instructors",
            new SetInstructorsRequest([new InstructorAssignmentItem(await UserIdAsync("gv.lan"), true)])));
        course.Instructors.Should().ContainSingle(i => i.Username == "gv.lan" && i.IsPrimary);
        return (course, course.Versions[0].CourseVersionId);
    }

    private static MultipartFormDataContent FileContent(string name, byte[] bytes)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(file, "file", name);
        return content;
    }

    [Fact(DisplayName = "Danh sách giảng viên để phân công không bị cắt khi có hơn 50 người")]
    public async Task Instructor_candidates_are_not_truncated()
    {
        var code = Suffix().ToLowerInvariant();
        await using (var ctx = _db.CreateContext())
        {
            var dept = await ctx.Departments.Select(d => d.DepartmentId).FirstAsync();
            ctx.Users.AddRange(Enumerable.Range(1, 60).Select(i => new User
            {
                EmployeeCode = $"{code}{i:00}", Username = $"{code}.{i:00}", FullName = $"Zz Giảng viên {i:00}", Email = $"{code}.{i:00}@bravo.test",
                DepartmentId = dept, PasswordHash = "x", PasswordChangedAt = DateTime.UtcNow,
                Roles = [new UserRole { RoleCode = RoleCodes.Instructor, GrantedAt = DateTime.UtcNow }],
            }));
            await ctx.SaveChangesAsync();
        }
        var tm = await host.LoginAsync("qldt");
        var list = (await tm.GetFromJsonAsync<List<InstructorDto>>("/api/courses/instructor-candidates"))!;
        list.Count(i => i.Username.StartsWith($"{code}.")).Should().Be(60);
    }

    [Fact(DisplayName = "Demo S2: QLĐT tạo khóa, phân công GV; GV thêm 2 chương, 4 hoạt động")]
    public async Task Instructor_builds_course_structure()
    {
        var (_, vid) = await CreateCourseAsync("BLENDED");
        var gv = await host.LoginAsync("gv.lan");

        var m1 = await Ok<ModuleDto>(await gv.PostAsJsonAsync($"/api/course-versions/{vid}/modules", new SaveModuleRequest("Tổng quan")));
        var m2 = await Ok<ModuleDto>(await gv.PostAsJsonAsync($"/api/course-versions/{vid}/modules", new SaveModuleRequest("Thực hành")));

        var video = await Ok<StoredFile>(await gv.PostAsync($"/api/course-versions/{vid}/files?kind=video", FileContent("gioi-thieu.mp4", TestFiles.Mp4(2048))));
        var pdf = await Ok<StoredFile>(await gv.PostAsync($"/api/course-versions/{vid}/files?kind=document", FileContent("tai-lieu.pdf", TestFiles.Pdf())));

        var a1 = await Ok<ActivityDto>(await gv.PostAsJsonAsync($"/api/modules/{m1.ModuleId}/activities",
            new SaveActivityRequest("Video giới thiệu", null, "VIDEO", ContentPath: video.RelativePath, VideoDurationSec: 600)));
        a1.MinWatchPercent.Should().Be(90);
        await Ok<ActivityDto>(await gv.PostAsJsonAsync($"/api/modules/{m1.ModuleId}/activities",
            new SaveActivityRequest("Đọc tài liệu", null, "DOCUMENT", ContentPath: pdf.RelativePath, RequireReadConfirm: true)));
        await Ok<ActivityDto>(await gv.PostAsJsonAsync($"/api/modules/{m2.ModuleId}/activities",
            new SaveActivityRequest("Buổi thực hành", null, "SESSION")));
        await Ok<ActivityDto>(await gv.PostAsJsonAsync($"/api/modules/{m2.ModuleId}/activities",
            new SaveActivityRequest("Kiểm tra cuối", null, "QUIZ", PrerequisiteActivityId: a1.ActivityId, PassScore: 80)));

        var outline = await gv.GetFromJsonAsync<VersionOutline>($"/api/course-versions/{vid}/outline");
        outline!.CanEdit.Should().BeTrue();
        outline.Modules.Select(m => m.Activities.Count).Should().Equal(2, 2);

        // Đổi thứ tự chương bằng nút lên/xuống
        (await gv.PostAsync($"/api/modules/{m2.ModuleId}/move?direction=up", null)).EnsureSuccessStatusCode();
        outline = await gv.GetFromJsonAsync<VersionOutline>($"/api/course-versions/{vid}/outline");
        outline!.Modules.Select(m => m.Title).Should().Equal("Thực hành", "Tổng quan");

        // GV phụ trách xem được học liệu, có hỗ trợ Range để tua video
        var req = new HttpRequestMessage(HttpMethod.Get, $"/api/activities/{a1.ActivityId}/content");
        req.Headers.Range = new RangeHeaderValue(0, 99);
        var partial = await gv.SendAsync(req);
        partial.StatusCode.Should().Be(HttpStatusCode.PartialContent);
        (await partial.Content.ReadAsByteArrayAsync()).Length.Should().Be(100);

        // Nhân viên không ghi danh không tải được học liệu qua URL trực tiếp
        var nv = await host.LoginAsync("nv.chi");
        (await nv.GetAsync($"/api/activities/{a1.ActivityId}/content")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "GV không phụ trách không xem, không sửa được khóa khác")]
    public async Task Other_instructor_is_blocked()
    {
        var (course, vid) = await CreateCourseAsync();
        var other = await host.LoginAsync("gv.minh");

        (await other.GetAsync($"/api/courses/{course.CourseId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await other.GetAsync($"/api/course-versions/{vid}/outline")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await other.PostAsJsonAsync($"/api/course-versions/{vid}/modules", new SaveModuleRequest("Chen ngang"))).StatusCode
            .Should().Be(HttpStatusCode.Forbidden);
        (await other.PutAsJsonAsync($"/api/courses/{course.CourseId}", new UpdateCourseRequest("Đổi tên", course.CategoryId, course.DeliveryMode, null, null, null)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var list = await other.GetFromJsonAsync<PagedResult<CourseListItem>>("/api/courses?pageSize=200");
        list!.Items.Should().NotContain(c => c.CourseId == course.CourseId);

        // NV không có quyền vào API soạn khóa
        (await (await host.LoginAsync("nv.an")).GetAsync("/api/courses")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        // Chỉ QLĐT phân công GV
        (await (await host.LoginAsync("gv.lan")).PutAsJsonAsync($"/api/courses/{course.CourseId}/instructors",
            new SetInstructorsRequest([]))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "Phiên bản đã xuất bản không sửa được")]
    public async Task Published_version_is_read_only()
    {
        var tm = await host.LoginAsync("qldt");
        var courses = await tm.GetFromJsonAsync<PagedResult<CourseListItem>>("/api/courses?q=ERP-101");
        var erp = courses!.Items.Should().ContainSingle().Subject;
        erp.LatestVersionStatus.Should().Be("PUBLISHED");

        var res = await tm.PostAsJsonAsync($"/api/course-versions/{erp.LatestVersionId}/modules", new SaveModuleRequest("Thêm vào bản đã xuất bản"));
        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        // Khóa đã xuất bản không đổi được hình thức
        var detail = await tm.GetFromJsonAsync<CourseDetail>($"/api/courses/{erp.CourseId}");
        detail!.DeliveryModeLocked.Should().BeTrue();
        (await tm.PutAsJsonAsync($"/api/courses/{erp.CourseId}", new UpdateCourseRequest(detail.Name, detail.CategoryId, "BLENDED", null, null, null)))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "Khóa Self-paced không có buổi học; tiên quyết không vòng lặp, cùng phiên bản")]
    public async Task Structure_rules()
    {
        var (_, vid) = await CreateCourseAsync();
        var gv = await host.LoginAsync("gv.lan");
        var m = await Ok<ModuleDto>(await gv.PostAsJsonAsync($"/api/course-versions/{vid}/modules", new SaveModuleRequest("Chương 1")));
        var url = $"/api/modules/{m.ModuleId}/activities";

        (await gv.PostAsJsonAsync(url, new SaveActivityRequest("Buổi học", null, "SESSION"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await gv.PostAsJsonAsync(url, new SaveActivityRequest("Video thiếu tệp", null, "VIDEO"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await gv.PostAsJsonAsync(url, new SaveActivityRequest("Quiz thiếu điểm đạt", null, "QUIZ"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var a = await Ok<ActivityDto>(await gv.PostAsJsonAsync(url, new SaveActivityRequest("Quiz A", null, "QUIZ", PassScore: 70)));
        var b = await Ok<ActivityDto>(await gv.PostAsJsonAsync(url, new SaveActivityRequest("Quiz B", null, "QUIZ", PrerequisiteActivityId: a.ActivityId, PassScore: 70)));
        // A ← B rồi đặt B ← A: vòng lặp
        (await gv.PutAsJsonAsync($"/api/activities/{a.ActivityId}",
            new SaveActivityRequest("Quiz A", null, "QUIZ", PrerequisiteActivityId: b.ActivityId, PassScore: 70))).StatusCode
            .Should().Be(HttpStatusCode.BadRequest);

        // Tiên quyết là hoạt động của khóa khác
        var tm = await host.LoginAsync("qldt");
        var sql = (await tm.GetFromJsonAsync<PagedResult<CourseListItem>>("/api/courses?q=SQL-101"))!.Items.Single();
        var sqlOutline = await tm.GetFromJsonAsync<VersionOutline>($"/api/course-versions/{sql.LatestVersionId}/outline");
        var foreign = sqlOutline!.Modules[0].Activities[0].ActivityId;
        (await gv.PostAsJsonAsync(url, new SaveActivityRequest("Quiz C", null, "QUIZ", PrerequisiteActivityId: foreign, PassScore: 70)))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Xóa A → B không còn tiên quyết
        (await gv.DeleteAsync($"/api/activities/{a.ActivityId}")).EnsureSuccessStatusCode();
        var outline = await gv.GetFromJsonAsync<VersionOutline>($"/api/course-versions/{vid}/outline");
        outline!.Modules[0].Activities.Should().ContainSingle(x => x.ActivityId == b.ActivityId && x.PrerequisiteActivityId == null);
    }

    [Fact(DisplayName = "Tệp sai loại bị từ chối khi tải lên")]
    public async Task Upload_rejects_disallowed_files()
    {
        var (_, vid) = await CreateCourseAsync();
        var gv = await host.LoginAsync("gv.lan");
        (await gv.PostAsync($"/api/course-versions/{vid}/files?kind=video", FileContent("virus.exe", new byte[10]))).StatusCode
            .Should().Be(HttpStatusCode.BadRequest);
        (await gv.PostAsync($"/api/course-versions/{vid}/files?kind=video", FileContent("slide.pdf", new byte[10]))).StatusCode
            .Should().Be(HttpStatusCode.BadRequest);
    }
}
