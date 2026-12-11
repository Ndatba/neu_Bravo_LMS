using System.Net;
using System.Net.Http.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Courses;
using BravoLms.Api.Features.Platform;
using BravoLms.Api.Features.Training;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Tests;

/// <summary>
/// Kiểm thử tích hợp Sprint 5: chương trình đào tạo (FR03-01), mở lớp Blended (FR03-03, AT-03),
/// lập lịch và phân công GV lớp (FR03-04, AT-05), kết thúc/hủy lớp (FR03-11).
/// </summary>
[Collection("db")]
public class TrainingSetupTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    private static async Task<T> Ok<T>(HttpResponseMessage res)
    {
        res.IsSuccessStatusCode.Should().BeTrue(await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<string> Fails(HttpResponseMessage res, HttpStatusCode expected)
    {
        var body = await res.Content.ReadAsStringAsync();
        res.StatusCode.Should().Be(expected, body);
        return body;
    }

    private static async Task<Dictionary<string, CourseListItem>> CoursesAsync(HttpClient tm) =>
        (await tm.GetFromJsonAsync<PagedResult<CourseListItem>>("/api/courses?pageSize=200"))!.Items.ToDictionary(c => c.Code);

    private static async Task<int> InstructorIdAsync(HttpClient tm, string username) =>
        (await tm.GetFromJsonAsync<List<InstructorDto>>("/api/courses/instructor-candidates"))!.Single(i => i.Username == username).UserId;

    private static DateOnly Today => ClassRules.Today(DateTime.UtcNow);

    /// <summary>Giờ Việt Nam của một ngày → UTC.</summary>
    private static DateTime At(DateOnly day, int hour, int minute = 0) =>
        day.ToDateTime(new TimeOnly(hour, minute), DateTimeKind.Utc) - ClassRules.LocalOffset;

    private async Task<(ClassSource Source, int SessionActivityId)> TkSourceAsync(HttpClient tm)
    {
        var sources = await tm.GetFromJsonAsync<List<ClassSource>>("/api/classes/sources");
        var tk = sources!.Single(s => s.CourseCode == "TK-201");
        await using var ctx = db.CreateContext();
        var activity = await ctx.LearningActivities
            .Where(a => a.CourseVersionId == tk.CourseVersionId && a.ActivityType == ActivityTypes.Session).Select(a => a.ActivityId).FirstAsync();
        return (tk, activity);
    }

    private static Task<HttpResponseMessage> OpenClass(HttpClient tm, int versionId, string code, DateOnly start, DateOnly end, int? capacity = 20) =>
        tm.PostAsJsonAsync("/api/classes", new CreateClassRequest(versionId, code, $"Lớp {code}", start, end, capacity));

    private static SessionRequest Session(int activityId, int instructorId, DateTime start, DateTime end, string? location = "Phòng 301") =>
        new(activityId, instructorId, start, end, location, null, null);

    [Fact]
    public async Task S5_demo_learning_path_with_three_courses()
    {
        var tm = await host.LoginAsync("qldt");
        var courses = await CoursesAsync(tm);
        var (erp, sql, tk) = (courses["ERP-101"].CourseId, courses["SQL-101"].CourseId, courses["TK-201"].CourseId);

        var code = $"ONB-{Suffix()}";
        var path = await Ok<PathDetail>(await tm.PostAsJsonAsync("/api/learning-paths",
            new CreatePathRequest(code.ToLowerInvariant(), "Onboarding triển khai", "Nhân viên mới Phòng Triển khai", 45)));
        path.Code.Should().Be(code);
        path.Status.Should().Be(PathStatus.Draft);
        path.ActivationIssues.Should().ContainSingle().Which.Should().Contain("chưa có khóa");
        await Fails(await tm.PostAsync($"/api/learning-paths/{path.LearningPathId}/activate", null), HttpStatusCode.UnprocessableEntity);

        // Tiên quyết đứng sau khóa cần nó → chặn; trùng khóa → chặn
        var bad = await Fails(await tm.PutAsJsonAsync($"/api/learning-paths/{path.LearningPathId}/courses",
            new SetPathCoursesRequest([new(tk, true, erp), new(erp)])), HttpStatusCode.BadRequest);
        bad.Should().Contain("phải đứng trước");
        await Fails(await tm.PutAsJsonAsync($"/api/learning-paths/{path.LearningPathId}/courses",
            new SetPathCoursesRequest([new(erp), new(erp)])), HttpStatusCode.BadRequest);

        path = await Ok<PathDetail>(await tm.PutAsJsonAsync($"/api/learning-paths/{path.LearningPathId}/courses",
            new SetPathCoursesRequest([new(erp), new(sql, IsRequired: false), new(tk, true, erp, AcceptPriorResult: false)])));
        path.Courses.Select(c => c.Code).Should().Equal("ERP-101", "SQL-101", "TK-201");
        path.Courses.Select(c => c.SortOrder).Should().Equal(1, 2, 3);
        path.Courses[2].PrerequisiteCourseId.Should().Be(erp);
        path.Courses[2].AcceptPriorResult.Should().BeFalse();
        path.Courses[1].IsRequired.Should().BeFalse();
        path.ActivationIssues.Should().BeEmpty();

        // Đổi thứ tự và bỏ khóa đang là tiên quyết (bỏ tiên quyết trước, xóa sau — khóa ngoại kép không chặn)
        path = await Ok<PathDetail>(await tm.PutAsJsonAsync($"/api/learning-paths/{path.LearningPathId}/courses",
            new SetPathCoursesRequest([new(sql), new(tk)])));
        path.Courses.Select(c => c.Code).Should().Equal("SQL-101", "TK-201");
        path.Courses.Should().OnlyContain(c => c.PrerequisiteCourseId == null);
        path = await Ok<PathDetail>(await tm.PutAsJsonAsync($"/api/learning-paths/{path.LearningPathId}/courses",
            new SetPathCoursesRequest([new(erp), new(sql, IsRequired: false), new(tk, true, erp)])));

        path = await Ok<PathDetail>(await tm.PostAsync($"/api/learning-paths/{path.LearningPathId}/activate", null));
        path.Status.Should().Be(PathStatus.Active);
        path.CoursesLocked.Should().BeFalse();

        var list = await tm.GetFromJsonAsync<PagedResult<PathListItem>>($"/api/learning-paths?q={code}");
        list!.Items.Should().ContainSingle(p => p.Code == code && p.CourseCount == 3 && p.RequiredCount == 2 && p.AssignedCount == 0);

        // Ngừng áp dụng → không sửa danh sách khóa; khôi phục được
        path = await Ok<PathDetail>(await tm.PostAsync($"/api/learning-paths/{path.LearningPathId}/archive", null));
        path.Status.Should().Be(PathStatus.Archived);
        await Fails(await tm.PutAsJsonAsync($"/api/learning-paths/{path.LearningPathId}/courses",
            new SetPathCoursesRequest([new(erp)])), HttpStatusCode.Conflict);
        path = await Ok<PathDetail>(await tm.PostAsync($"/api/learning-paths/{path.LearningPathId}/activate", null));
        path.Status.Should().Be(PathStatus.Active);

        var history = await db.CreateContext().AuditLogs
            .Where(l => l.EntityType == "LearningPath" && l.EntityId == path.LearningPathId).Select(l => l.Action).ToListAsync();
        history.Should().Contain(["PATH_CREATE", "PATH_COURSES", "PATH_ACTIVATE", "PATH_ARCHIVE", "PATH_RESTORE"]);
    }

    [Fact]
    public async Task Assigned_path_locks_courses_and_draft_course_blocks_activation()
    {
        var tm = await host.LoginAsync("qldt");
        var courses = await CoursesAsync(tm);

        // ONB-TK trong dữ liệu mẫu đã giao cho nv.an, nv.binh
        var seeded = (await tm.GetFromJsonAsync<PagedResult<PathListItem>>("/api/learning-paths?q=ONB-TK"))!.Items.Single(p => p.Code == "ONB-TK");
        seeded.AssignedCount.Should().Be(2);
        var detail = await tm.GetFromJsonAsync<PathDetail>($"/api/learning-paths/{seeded.LearningPathId}");
        detail!.CoursesLocked.Should().BeTrue();
        var body = await Fails(await tm.PutAsJsonAsync($"/api/learning-paths/{seeded.LearningPathId}/courses",
            new SetPathCoursesRequest([new(courses["ERP-101"].CourseId)])), HttpStatusCode.Conflict);
        body.Should().Contain("PATH_LOCKED");

        // Khóa mới chỉ có bản Nháp → không áp dụng được chương trình
        var cat = (await tm.GetFromJsonAsync<List<CategoryDto>>("/api/categories?type=COURSE"))!.First().CategoryId;
        var draftCourse = await Ok<CourseDetail>(await tm.PostAsJsonAsync("/api/courses",
            new CreateCourseRequest($"NEW-{Suffix()}", "Khóa nháp", cat, DeliveryModes.SelfPaced, null, null, null, 2, null)));
        var path = await Ok<PathDetail>(await tm.PostAsJsonAsync("/api/learning-paths", new CreatePathRequest($"P-{Suffix()}", "Thử", null, null)));
        path = await Ok<PathDetail>(await tm.PutAsJsonAsync($"/api/learning-paths/{path.LearningPathId}/courses",
            new SetPathCoursesRequest([new(courses["ERP-101"].CourseId), new(draftCourse.CourseId)])));
        path.ActivationIssues.Should().ContainSingle().Which.Should().Contain("chưa có phiên bản xuất bản");
        (await Fails(await tm.PostAsync($"/api/learning-paths/{path.LearningPathId}/activate", null), HttpStatusCode.UnprocessableEntity))
            .Should().Contain("chưa có phiên bản xuất bản");

        // Chương trình là việc của QLĐT
        var gv = await host.LoginAsync("gv.minh");
        await Fails(await gv.GetAsync("/api/learning-paths"), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Class_cannot_open_from_self_paced_or_unpublished_version()
    {
        var tm = await host.LoginAsync("qldt");
        var courses = await CoursesAsync(tm);
        var sources = await tm.GetFromJsonAsync<List<ClassSource>>("/api/classes/sources");
        sources!.Should().OnlyContain(s => s.CourseCode != "ERP-101" && s.CourseCode != "SQL-101");
        sources.Should().Contain(s => s.CourseCode == "TK-201");

        // AT-03: Self-paced
        await using var ctx = db.CreateContext();
        var erpVersion = await ctx.CourseVersions.Where(v => v.CourseId == courses["ERP-101"].CourseId && v.Status == VersionStatus.Published)
            .Select(v => v.CourseVersionId).SingleAsync();
        (await Fails(await OpenClass(tm, erpVersion, $"X-{Suffix()}", Today.AddDays(10), Today.AddDays(12)), HttpStatusCode.BadRequest))
            .Should().Contain("NOT_BLENDED");

        // AT-03: Blended nhưng phiên bản còn Nháp
        var cat = (await tm.GetFromJsonAsync<List<CategoryDto>>("/api/categories?type=COURSE"))!.First().CategoryId;
        var blended = await Ok<CourseDetail>(await tm.PostAsJsonAsync("/api/courses",
            new CreateCourseRequest($"BL-{Suffix()}", "Blended nháp", cat, DeliveryModes.Blended, null, null, null, 4, null)));
        (await Fails(await OpenClass(tm, blended.Versions[0].CourseVersionId, $"X-{Suffix()}", Today.AddDays(10), Today.AddDays(12)),
            HttpStatusCode.BadRequest)).Should().Contain("VERSION_NOT_PUBLISHED");

        // Ngày sai, lớp đã qua, mã có dấu, GV không mở lớp
        var (tk, _) = await TkSourceAsync(tm);
        await Fails(await OpenClass(tm, tk.CourseVersionId, $"X-{Suffix()}", Today.AddDays(12), Today.AddDays(10)), HttpStatusCode.BadRequest);
        await Fails(await OpenClass(tm, tk.CourseVersionId, $"X-{Suffix()}", Today.AddDays(-10), Today.AddDays(-1)), HttpStatusCode.BadRequest);
        await Fails(await OpenClass(tm, tk.CourseVersionId, "LỚP-1", Today.AddDays(10), Today.AddDays(12)), HttpStatusCode.BadRequest);
        var gv = await host.LoginAsync("gv.minh");
        await Fails(await OpenClass(gv, tk.CourseVersionId, $"X-{Suffix()}", Today.AddDays(10), Today.AddDays(12)), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task S5_demo_open_class_schedule_three_sessions_and_assign_instructors()
    {
        var tm = await host.LoginAsync("qldt");
        var (tk, sessionActivity) = await TkSourceAsync(tm);
        var minh = await InstructorIdAsync(tm, "gv.minh");
        var lan = await InstructorIdAsync(tm, "gv.lan");
        var start = Today.AddDays(60);
        var end = start.AddDays(9);
        var code = $"TK-{Suffix()}";

        var cls = await Ok<ClassDetail>(await OpenClass(tm, tk.CourseVersionId, code, start, end));
        cls.Status.Should().Be(ClassStatus.Draft);
        cls.SessionActivities.Should().ContainSingle(a => a.ActivityId == sessionActivity && a.ScheduledCount == 0);

        // Buổi học cần GV thuộc lớp
        await Fails(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
            Session(sessionActivity, minh, At(start, 8), At(start, 11))), HttpStatusCode.BadRequest);
        cls = await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/instructors",
            new SetClassInstructorsRequest([new(minh, true)])));
        cls.Instructors.Should().ContainSingle(i => i.UserId == minh && i.IsPrimary);
        await Fails(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
            Session(sessionActivity, lan, At(start, 8), At(start, 11))), HttpStatusCode.BadRequest);

        // AT-05: buổi ngoài thời gian lớp bị chặn; thiếu phòng/link bị chặn
        (await Fails(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
            Session(sessionActivity, minh, At(start.AddDays(-1), 8), At(start.AddDays(-1), 11))), HttpStatusCode.BadRequest))
            .Should().Contain("thời gian lớp");
        await Fails(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
            Session(sessionActivity, minh, At(start, 8), At(start, 11), location: null)), HttpStatusCode.BadRequest);

        // Buổi hợp lệ → lớp tự chuyển Đã lập lịch; thêm buổi thứ 2, 3 (buổi bù cho cùng hoạt động)
        cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
            Session(sessionActivity, minh, At(start, 8), At(start, 11))));
        cls.Status.Should().Be(ClassStatus.Scheduled);
        await Fails(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
            Session(sessionActivity, minh, At(start, 10), At(start, 12))), HttpStatusCode.BadRequest); // trùng giờ trong lớp
        cls = await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/instructors",
            new SetClassInstructorsRequest([new(minh, true), new(lan, false)])));
        cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
            Session(sessionActivity, lan, At(start.AddDays(2), 13, 30), At(start.AddDays(2), 16, 30))));
        cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
            new SessionRequest(sessionActivity, minh, At(end, 8), At(end, 11), null, "https://meet.example.com/tk", "Cài BRAVO 8")));
        cls.Sessions.Should().HaveCount(3);
        cls.Sessions.Select(s => s.StartTime).Should().BeInAscendingOrder();
        cls.SessionActivities.Single().ScheduledCount.Should().Be(3);

        // GV đã có lịch ở lớp khác cùng giờ → chặn
        var other = await Ok<ClassDetail>(await OpenClass(tm, tk.CourseVersionId, $"TK-{Suffix()}", start, end));
        await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{other.ClassId}/instructors", new SetClassInstructorsRequest([new(minh, true)])));
        (await Fails(await tm.PostAsJsonAsync($"/api/classes/{other.ClassId}/sessions",
            Session(sessionActivity, minh, At(start, 9), At(start, 10))), HttpStatusCode.BadRequest)).Should().Contain(code);

        // Không bỏ được GV còn buổi dạy; dời buổi rồi mới bỏ
        var lanSession = cls.Sessions.Single(s => s.InstructorId == lan);
        await Fails(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/instructors",
            new SetClassInstructorsRequest([new(minh, true)])), HttpStatusCode.BadRequest);
        cls = await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/sessions/{lanSession.SessionId}",
            Session(sessionActivity, minh, At(start.AddDays(3), 13, 30), At(start.AddDays(3), 16, 30))));
        cls = await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/instructors",
            new SetClassInstructorsRequest([new(minh, true)])));

        // Thu hẹp thời gian lớp làm buổi rơi ra ngoài → chặn
        await Fails(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}",
            new UpdateClassRequest(cls.Name, start, end.AddDays(-1), 20)), HttpStatusCode.BadRequest);

        // Hủy hết buổi → về Nháp; hủy cần lý do
        foreach (var s in cls.Sessions.Take(2))
            cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions/{s.SessionId}/cancel", new ReasonRequest("Đổi kế hoạch")));
        cls.Status.Should().Be(ClassStatus.Scheduled);
        await Fails(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions/{cls.Sessions[2].SessionId}/cancel", new ReasonRequest(" ")), HttpStatusCode.BadRequest);
        cls = await Ok<ClassDetail>(await tm.DeleteAsync($"/api/classes/{cls.ClassId}/sessions/{cls.Sessions[2].SessionId}"));
        cls.Status.Should().Be(ClassStatus.Draft);
        cls.Sessions.Should().HaveCount(2).And.OnlyContain(s => s.Status == SessionStatus.Cancelled);

        // Phạm vi GV: gv.minh thấy lớp, gv.lan (đã bị bỏ) không; GV chỉ xem, không sửa
        var gvMinh = await host.LoginAsync("gv.minh");
        (await gvMinh.GetFromJsonAsync<PagedResult<ClassListItem>>($"/api/classes?q={code}"))!.Items.Should().ContainSingle();
        (await gvMinh.GetFromJsonAsync<ClassDetail>($"/api/classes/{cls.ClassId}"))!.CanManage.Should().BeFalse();
        await Fails(await gvMinh.PutAsJsonAsync($"/api/classes/{cls.ClassId}", new UpdateClassRequest("x", start, end, 5)), HttpStatusCode.Forbidden);
        var gvLan = await host.LoginAsync("gv.lan");
        await Fails(await gvLan.GetAsync($"/api/classes/{cls.ClassId}"), HttpStatusCode.Forbidden);
        (await gvLan.GetFromJsonAsync<PagedResult<ClassListItem>>($"/api/classes?q={code}"))!.Items.Should().BeEmpty();

        // GV được phân công và GV buổi học nhận thông báo
        var notes = await gvMinh.GetFromJsonAsync<NotificationPage>("/api/notifications?pageSize=50");
        notes!.Items.Should().Contain(n => n.Title.Contains(code) && n.Link == $"/classes/{cls.ClassId}");
    }

    [Fact]
    public async Task Cancel_class_cancels_active_enrollments_and_complete_makes_forum_read_only()
    {
        var tm = await host.LoginAsync("qldt");
        var (tk, sessionActivity) = await TkSourceAsync(tm);
        var minh = await InstructorIdAsync(tm, "gv.minh");

        // Lớp có một học viên (ghi danh tạo thẳng trong CSDL — giao học/đăng ký làm ở S6, S7)
        var cls = await Ok<ClassDetail>(await OpenClass(tm, tk.CourseVersionId, $"TK-{Suffix()}", Today.AddDays(90), Today.AddDays(95), capacity: 5));
        await using (var ctx = db.CreateContext())
        {
            var chi = await ctx.Users.SingleAsync(u => u.Username == "nv.chi");
            ctx.Enrollments.Add(new Enrollment
            {
                UserId = chi.UserId, CourseId = tk.CourseId, CourseVersionId = tk.CourseVersionId, ClassId = cls.ClassId,
                Source = EnrollmentSources.Self, EnrolledAt = DateTime.UtcNow, Status = EnrollmentStatus.NotStarted,
            });
            await ctx.Classes.Where(c => c.ClassId == cls.ClassId).ExecuteUpdateAsync(u => u.SetProperty(c => c.EnrolledCount, 1));
            await ctx.SaveChangesAsync();
        }
        await Fails(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}", new UpdateClassRequest(cls.Name, cls.StartDate, cls.EndDate, 1)), HttpStatusCode.OK);
        await Fails(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/complete", new { }), HttpStatusCode.Conflict); // chưa tới ngày
        await Fails(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/cancel", new ReasonRequest("")), HttpStatusCode.BadRequest);

        cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/cancel", new ReasonRequest("Không đủ học viên")));
        cls.Status.Should().Be(ClassStatus.Cancelled);
        cls.EnrolledCount.Should().Be(0);
        cls.ForumReadOnly.Should().BeTrue();
        cls.IsOpen.Should().BeFalse();
        await using (var ctx = db.CreateContext())
        {
            (await ctx.Enrollments.Where(e => e.ClassId == cls.ClassId).Select(e => e.Status).SingleAsync()).Should().Be(EnrollmentStatus.Cancelled);
            (await ctx.AuditLogs.AnyAsync(l => l.Action == "CLASS_CANCEL" && l.EntityId == cls.ClassId && l.Note == "Không đủ học viên")).Should().BeTrue();
        }
        var chiClient = await host.LoginAsync("nv.chi");
        (await chiClient.GetFromJsonAsync<NotificationPage>("/api/notifications?pageSize=50"))!.Items
            .Should().Contain(n => n.Title.Contains(cls.Code) && n.Content == "Không đủ học viên");
        await Fails(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
            Session(sessionActivity, minh, At(cls.StartDate, 8), At(cls.StartDate, 9))), HttpStatusCode.Conflict);

        // Lớp bắt đầu hôm nay: lập lịch → tiến trình nền chuyển Đang diễn ra → kết thúc, diễn đàn chỉ đọc
        var today = await Ok<ClassDetail>(await OpenClass(tm, tk.CourseVersionId, $"TK-{Suffix()}", Today, Today.AddDays(1)));
        await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{today.ClassId}/instructors", new SetClassInstructorsRequest([new(minh, true)])));
        today = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{today.ClassId}/sessions",
            Session(sessionActivity, minh, At(Today.AddDays(1), 5), At(Today.AddDays(1), 6))));
        today.Status.Should().Be(ClassStatus.Scheduled);
        await using (var ctx = db.CreateContext())
            (await ClassLifecycle.AdvanceAsync(ctx, Today, CancellationToken.None)).Should().BeGreaterThanOrEqualTo(1);
        today = (await tm.GetFromJsonAsync<ClassDetail>($"/api/classes/{today.ClassId}"))!;
        today.Status.Should().Be(ClassStatus.InProgress);
        today.CanComplete.Should().BeTrue();
        today = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{today.ClassId}/complete", new { }));
        today.Status.Should().Be(ClassStatus.Completed);
        today.ForumReadOnly.Should().BeTrue();
        await Fails(await tm.PostAsJsonAsync($"/api/classes/{today.ClassId}/cancel", new ReasonRequest("x")), HttpStatusCode.Conflict);

        var history = await tm.GetFromJsonAsync<List<ClassHistoryItem>>($"/api/classes/{today.ClassId}/history");
        history!.Select(h => h.Action).Should().Contain(["CLASS_CREATE", "SESSION_CREATE", "CLASS_SCHEDULED", "CLASS_COMPLETE"]);
    }
}
