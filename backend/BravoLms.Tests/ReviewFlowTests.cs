using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Auth;
using BravoLms.Api.Features.Courses;
using BravoLms.Api.Features.Platform;
using FluentAssertions;

namespace BravoLms.Tests;

/// <summary>Kiểm thử tích hợp Sprint 3: câu hỏi, gửi duyệt, duyệt/trả về, xuất bản, phiên bản mới, thông báo (AD01).</summary>
[Collection("db")]
public class ReviewFlowTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private readonly DatabaseFixture _db = db;

    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    private static async Task<T> Ok<T>(HttpResponseMessage res)
    {
        res.IsSuccessStatusCode.Should().BeTrue(await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private static readonly List<QuestionOption> TwoOptions =
        [new("", "Phiếu nhập kho", true), new("", "Phiếu xuất kho", false)];

    private async Task<int> UserIdAsync(string username) =>
        (await (await host.LoginAsync(username)).GetFromJsonAsync<MeResponse>("/api/auth/me"))!.UserId;

    /// <summary>Khóa Self-paced có 1 chương: video (đủ cấu hình) + quiz chưa có câu hỏi. GV chính: gv.lan.</summary>
    private async Task<(int CourseId, int Vid, int QuizId, int VideoId)> DraftCourseAsync()
    {
        var tm = await host.LoginAsync("qldt");
        var categories = await tm.GetFromJsonAsync<List<CategoryDto>>("/api/categories?type=COURSE");
        var course = await Ok<CourseDetail>(await tm.PostAsJsonAsync("/api/courses", new CreateCourseRequest(
            $"R-{Suffix()}", "Kiểm duyệt (test)", categories![0].CategoryId, "SELF_PACED", null, null, null, 2, 30)));
        await Ok<CourseDetail>(await tm.PutAsJsonAsync($"/api/courses/{course.CourseId}/instructors",
            new SetInstructorsRequest([new InstructorAssignmentItem(await UserIdAsync("gv.lan"), true)])));
        var vid = course.Versions[0].CourseVersionId;

        var gv = await host.LoginAsync("gv.lan");
        var m = await Ok<ModuleDto>(await gv.PostAsJsonAsync($"/api/course-versions/{vid}/modules", new SaveModuleRequest("Chương 1")));
        var upload = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(TestFiles.Mp4(1024));
        bytes.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        upload.Add(bytes, "file", "bai-1.mp4");
        var file = await Ok<StoredFile>(await gv.PostAsync($"/api/course-versions/{vid}/files?kind=video", upload));
        var video = await Ok<ActivityDto>(await gv.PostAsJsonAsync($"/api/modules/{m.ModuleId}/activities",
            new SaveActivityRequest("Bài giảng", null, "VIDEO", ContentPath: file.RelativePath, VideoDurationSec: 300)));
        var quiz = await Ok<ActivityDto>(await gv.PostAsJsonAsync($"/api/modules/{m.ModuleId}/activities",
            new SaveActivityRequest("Kiểm tra", null, "QUIZ", PrerequisiteActivityId: video.ActivityId, PassScore: 70)));
        return (course.CourseId, vid, quiz.ActivityId, video.ActivityId);
    }

    private static async Task<NotificationDto?> LatestNotificationAsync(HttpClient client, int vid) =>
        (await client.GetFromJsonAsync<NotificationPage>("/api/notifications"))!.Items
        .FirstOrDefault(n => n.Link != null && n.Link.EndsWith($"/versions/{vid}"));

    [Fact(DisplayName = "QLĐT đăng ngay phiên bản Nháp: vẫn kiểm tra nội dung, thay bản cũ, ghi nhật ký; GV không được")]
    public async Task Manager_publishes_now()
    {
        var (courseId, vid, quizId, _) = await DraftCourseAsync();
        var gv = await host.LoginAsync("gv.lan");
        var tm = await host.LoginAsync("qldt");
        Task<HttpResponseMessage> Now(HttpClient c, int v) => c.PostAsync($"/api/course-versions/{v}/publish-now", null);

        (await Now(tm, vid)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "quiz chưa có câu hỏi");
        await Ok<QuestionDto>(await gv.PostAsJsonAsync($"/api/activities/{quizId}/questions",
            new SaveQuestionRequest("SINGLE", "Chứng từ nào làm tăng tồn kho?", TwoOptions)));
        (await Now(gv, vid)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Ok<VersionSummary>(await Now(tm, vid))).Status.Should().Be("PUBLISHED");
        (await LatestNotificationAsync(gv, vid))!.Type.Should().Be(NotificationTypes.Publish);
        (await Now(tm, vid)).StatusCode.Should().Be(HttpStatusCode.Conflict, "đã xuất bản rồi");

        // Bản đang chờ duyệt phải duyệt theo đường bình thường; đăng ngay bản 2 thì bản 1 lưu trữ
        var v2 = await Ok<VersionSummary>(await tm.PostAsJsonAsync($"/api/courses/{courseId}/versions", new NewVersionRequest(null)));
        await Ok<VersionSummary>(await gv.PostAsync($"/api/course-versions/{v2.CourseVersionId}/submit", null));
        (await Now(tm, v2.CourseVersionId)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        await Ok<VersionSummary>(await tm.PostAsJsonAsync($"/api/course-versions/{v2.CourseVersionId}/return", new ReviewDecisionRequest("Sửa")));
        await Ok<VersionSummary>(await Now(tm, v2.CourseVersionId));
        var detail = (await tm.GetFromJsonAsync<CourseDetail>($"/api/courses/{courseId}"))!;
        detail.Versions.Select(v => v.Status).Should().BeEquivalentTo(["PUBLISHED", "ARCHIVED"]);
        (await tm.GetFromJsonAsync<List<HistoryItem>>($"/api/courses/{courseId}/history"))!
            .Count(h => h.Action == "VERSION_PUBLISH" && h.Note!.Contains("Đăng ngay")).Should().Be(2);
    }

    [Fact(DisplayName = "Demo S3 — AD01: soạn → gửi duyệt → bị trả về → sửa → xuất bản → tạo phiên bản 2")]
    public async Task Full_review_flow()
    {
        var (courseId, vid, quizId, videoId) = await DraftCourseAsync();
        var gv = await host.LoginAsync("gv.lan");
        var tm = await host.LoginAsync("qldt");

        // AD01-A2: quiz chưa có câu hỏi → 422 kèm danh sách lỗi, vẫn ở Nháp
        var res = await gv.PostAsync($"/api/course-versions/{vid}/submit", null);
        res.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var problem = await res.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("code").GetString().Should().Be("CONTENT_INVALID");
        problem.GetProperty("issues").EnumerateArray().Should().Contain(i => i.GetProperty("activityId").GetInt32() == quizId);

        // Thêm câu hỏi → kiểm tra hợp lệ → gửi duyệt
        await Ok<QuestionDto>(await gv.PostAsJsonAsync($"/api/activities/{quizId}/questions",
            new SaveQuestionRequest("SINGLE", "Chứng từ nào làm tăng tồn kho?", TwoOptions)));
        (await gv.GetFromJsonAsync<CheckResult>($"/api/course-versions/{vid}/check"))!.Valid.Should().BeTrue();
        (await Ok<VersionSummary>(await gv.PostAsync($"/api/course-versions/{vid}/submit", null))).Status.Should().Be("PENDING");

        // Chờ duyệt: không sửa được nội dung, câu hỏi; GV không tự xuất bản được
        (await gv.PostAsJsonAsync($"/api/activities/{quizId}/questions",
            new SaveQuestionRequest("SINGLE", "Câu thêm?", TwoOptions))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await gv.PostAsJsonAsync($"/api/course-versions/{vid}/publish", new ReviewDecisionRequest(null)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // QLĐT nhận thông báo và thấy phiên bản trong danh sách chờ duyệt
        var n = await LatestNotificationAsync(tm, vid);
        n.Should().NotBeNull();
        n!.Type.Should().Be(NotificationTypes.Review);
        n.Link.Should().Be($"/courses/{courseId}/versions/{vid}");
        (await tm.GetFromJsonAsync<List<PendingReview>>("/api/reviews/pending"))!
            .Should().Contain(p => p.CourseVersionId == vid && p.SubmittedBy != null);

        // AD01-A3: trả về bắt buộc có phản hồi; về Nháp; GV nhận thông báo kèm phản hồi
        (await tm.PostAsJsonAsync($"/api/course-versions/{vid}/return", new ReviewDecisionRequest(" ")))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var returned = await Ok<VersionSummary>(await tm.PostAsJsonAsync($"/api/course-versions/{vid}/return",
            new ReviewDecisionRequest("Bổ sung câu hỏi về phiếu xuất")));
        returned.Status.Should().Be("DRAFT");
        returned.ReviewNote.Should().Be("Bổ sung câu hỏi về phiếu xuất");
        (await LatestNotificationAsync(gv, vid))!.Content.Should().Be("Bổ sung câu hỏi về phiếu xuất");

        // GV sửa, gửi lại; QLĐT xuất bản
        await Ok<QuestionDto>(await gv.PostAsJsonAsync($"/api/activities/{quizId}/questions",
            new SaveQuestionRequest("MULTIPLE", "Chứng từ nào làm giảm tồn kho?",
                [new("", "Phiếu xuất kho", true), new("", "Phiếu chuyển kho", true), new("", "Phiếu nhập kho", false)])));
        (await Ok<VersionSummary>(await gv.PostAsync($"/api/course-versions/{vid}/submit", null))).ReviewNote.Should().BeNull();
        var published = await Ok<VersionSummary>(await tm.PostAsJsonAsync($"/api/course-versions/{vid}/publish",
            new ReviewDecisionRequest("Đạt yêu cầu")));
        published.Status.Should().Be("PUBLISHED");
        published.PublishedAt.Should().NotBeNull();
        (await LatestNotificationAsync(gv, vid))!.Type.Should().Be(NotificationTypes.Publish);

        // Phiên bản 2 sao chép đủ nội dung, tiên quyết trỏ hoạt động mới
        var v2 = await Ok<VersionSummary>(await gv.PostAsJsonAsync($"/api/courses/{courseId}/versions", new NewVersionRequest("Thêm bài 2")));
        v2.VersionNo.Should().Be(2);
        v2.Status.Should().Be("DRAFT");
        (await gv.PostAsJsonAsync($"/api/courses/{courseId}/versions", new NewVersionRequest(null)))
            .StatusCode.Should().Be(HttpStatusCode.Conflict); // đã có bản Nháp
        var outline2 = (await gv.GetFromJsonAsync<VersionOutline>($"/api/course-versions/{v2.CourseVersionId}/outline"))!;
        var acts = outline2.Modules.Single().Activities;
        acts.Should().HaveCount(2);
        acts.Select(a => a.ActivityId).Should().NotContain([quizId, videoId]);
        var quiz2 = acts.Single(a => a.ActivityType == "QUIZ");
        quiz2.QuestionCount.Should().Be(2);
        quiz2.PrerequisiteActivityId.Should().Be(acts.Single(a => a.ActivityType == "VIDEO").ActivityId);

        // Sửa bản 2 không đụng bản 1 (BR-10); xuất bản bản 2 → bản 1 Lưu trữ
        (await gv.DeleteAsync($"/api/activities/{quiz2.ActivityId}")).EnsureSuccessStatusCode();
        (await gv.GetFromJsonAsync<List<QuestionDto>>($"/api/activities/{quizId}/questions"))!.Should().HaveCount(2);
        (await gv.PostAsync($"/api/course-versions/{v2.CourseVersionId}/submit", null)).EnsureSuccessStatusCode();
        await Ok<VersionSummary>(await tm.PostAsJsonAsync($"/api/course-versions/{v2.CourseVersionId}/publish", new ReviewDecisionRequest(null)));
        var detail = (await tm.GetFromJsonAsync<CourseDetail>($"/api/courses/{courseId}"))!;
        detail.Versions.Select(v => (v.VersionNo, v.Status)).Should().Equal((2, "PUBLISHED"), (1, "ARCHIVED"));

        // Lịch sử duyệt đọc từ AuditLogs
        var history = (await gv.GetFromJsonAsync<List<HistoryItem>>($"/api/courses/{courseId}/history"))!;
        history.Select(h => h.Action).Should().Contain(["VERSION_SUBMIT", "VERSION_RETURN", "VERSION_PUBLISH", "VERSION_CREATE", "VERSION_ARCHIVE"]);
        history.Should().Contain(h => h.Action == "VERSION_RETURN" && h.VersionNo == 1 && h.Note == "Bổ sung câu hỏi về phiếu xuất");
    }

    [Fact(DisplayName = "Câu hỏi: kiểm tra đáp án, chỉ quiz có câu hỏi, sao chép giữa quiz, GV khác bị chặn")]
    public async Task Question_rules_and_copy()
    {
        var (_, vid, quizId, videoId) = await DraftCourseAsync();
        var gv = await host.LoginAsync("gv.lan");

        (await gv.PostAsJsonAsync($"/api/activities/{quizId}/questions",
            new SaveQuestionRequest("SINGLE", "Hai đáp án đúng?", [new("", "A", true), new("", "B", true)])))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await gv.PostAsJsonAsync($"/api/activities/{videoId}/questions",
            new SaveQuestionRequest("SINGLE", "Câu hỏi?", TwoOptions))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var q1 = await Ok<QuestionDto>(await gv.PostAsJsonAsync($"/api/activities/{quizId}/questions",
            new SaveQuestionRequest("TRUE_FALSE", "Phiếu nhập làm tăng tồn kho.", [new("x", "Đúng", true), new("y", "Sai", false)])));
        q1.Options.Select(o => o.Key).Should().Equal("A", "B");
        await Ok<QuestionDto>(await gv.PostAsJsonAsync($"/api/activities/{quizId}/questions",
            new SaveQuestionRequest("SINGLE", "Câu 2?", TwoOptions)));

        // Sao chép sang một quiz khác của khóa khác
        var (_, _, quiz2Id, _) = await DraftCourseAsync();
        (await gv.GetFromJsonAsync<List<QuizSource>>($"/api/quiz-sources?excludeActivityId={quiz2Id}"))!
            .Should().Contain(s => s.ActivityId == quizId && s.QuestionCount == 2);
        var copied = await Ok<List<QuestionDto>>(await gv.PostAsJsonAsync($"/api/activities/{quiz2Id}/questions/copy",
            new CopyQuestionsRequest(quizId, [q1.QuestionId])));
        copied.Should().ContainSingle(q => q.Content == q1.Content && q.QuestionId != q1.QuestionId);

        // GV không phụ trách: không đọc được câu hỏi (có đáp án), không sao chép được từ khóa này
        var other = await host.LoginAsync("gv.minh");
        (await other.GetAsync($"/api/activities/{quizId}/questions")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        // Nhân viên không gọi được API soạn câu hỏi
        (await (await host.LoginAsync("nv.chi")).GetAsync($"/api/activities/{quizId}/questions")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Đổi thứ tự và xóa
        (await gv.PostAsync($"/api/questions/{q1.QuestionId}/move?direction=down", null)).EnsureSuccessStatusCode();
        var list = (await gv.GetFromJsonAsync<List<QuestionDto>>($"/api/activities/{quizId}/questions"))!;
        list.Select(q => q.QuestionId).Last().Should().Be(q1.QuestionId);
        (await gv.DeleteAsync($"/api/questions/{q1.QuestionId}")).EnsureSuccessStatusCode();
        (await gv.GetFromJsonAsync<List<QuestionDto>>($"/api/activities/{quizId}/questions"))!.Should().ContainSingle(q => q.SortOrder == 1);
        _ = vid;
    }

    [Fact(DisplayName = "Thông báo: chỉ của mình, đánh dấu đã đọc, đọc tất cả")]
    public async Task Notifications_read_state()
    {
        var (courseId, _, _, _) = await DraftCourseAsync(); // gv.lan nhận thông báo phân công
        var gv = await host.LoginAsync("gv.lan");
        var page = (await gv.GetFromJsonAsync<NotificationPage>("/api/notifications?unreadOnly=true"))!;
        var assign = page.Items.First(n => n.Link == $"/courses/{courseId}");
        assign.Type.Should().Be(NotificationTypes.Assignment);
        var before = (await gv.GetFromJsonAsync<UnreadCount>("/api/notifications/unread-count"))!.Count;
        before.Should().BeGreaterThan(0);

        // Người khác không đánh dấu được thông báo của gv.lan
        (await (await host.LoginAsync("gv.minh")).PostAsync($"/api/notifications/{assign.NotificationId}/read", null))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await gv.PostAsync($"/api/notifications/{assign.NotificationId}/read", null)).EnsureSuccessStatusCode();
        (await gv.GetFromJsonAsync<UnreadCount>("/api/notifications/unread-count"))!.Count.Should().Be(before - 1);
        (await gv.PostAsync("/api/notifications/read-all", null)).EnsureSuccessStatusCode();
        (await gv.GetFromJsonAsync<UnreadCount>("/api/notifications/unread-count"))!.Count.Should().Be(0);
    }

    [Fact(DisplayName = "Ngừng công bố: chặn gửi duyệt và tạo phiên bản; khôi phục được")]
    public async Task Archive_course()
    {
        var (courseId, vid, quizId, _) = await DraftCourseAsync();
        var tm = await host.LoginAsync("qldt");
        var gv = await host.LoginAsync("gv.lan");
        await Ok<QuestionDto>(await gv.PostAsJsonAsync($"/api/activities/{quizId}/questions",
            new SaveQuestionRequest("SINGLE", "Câu 1?", TwoOptions)));

        (await gv.PostAsJsonAsync($"/api/courses/{courseId}/archive", new ArchiveCourseRequest("Hết dùng")))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await tm.PostAsJsonAsync($"/api/courses/{courseId}/archive", new ArchiveCourseRequest("Thay bằng khóa mới"))).EnsureSuccessStatusCode();
        (await tm.GetFromJsonAsync<CourseDetail>($"/api/courses/{courseId}"))!.Status.Should().Be("ARCHIVED");
        (await gv.PostAsync($"/api/course-versions/{vid}/submit", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await tm.PostAsync($"/api/courses/{courseId}/restore", null)).EnsureSuccessStatusCode();
        (await gv.PostAsync($"/api/course-versions/{vid}/submit", null)).EnsureSuccessStatusCode();
    }
}
