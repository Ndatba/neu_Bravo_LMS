using System.Net;
using System.Net.Http.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Data.Seed;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Courses;
using BravoLms.Api.Features.Learning;
using BravoLms.Api.Features.Training;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Tests;

/// <summary>
/// Kiểm thử tích hợp Sprint 7: tự đăng ký (AD03, FR03-06 → 08, AT-06), khóa đào tạo và nhiệm vụ của tôi (FR04-01, FR03-12),
/// trang học Self-paced (FR04-02 → 05, AT-07, AT-08): tiên quyết, chặn tua video, tiếp tục học, xác nhận đọc, xét hoàn thành.
/// Mỗi test tạo phòng ban và nhân viên riêng để không phụ thuộc dữ liệu của test khác.
/// </summary>
[Collection("db")]
public class LearningTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
    private static DateOnly Today => ClassRules.Today(DateTime.UtcNow);
    private static string? _hash;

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

    /// <summary>Phòng ban mới (không trùng đối tượng mở đăng ký của test khác) và <paramref name="count"/> nhân viên vai trò EMP.</summary>
    private async Task<(int DepartmentId, string[] Usernames)> NewTeamAsync(int count)
    {
        await using var ctx = db.CreateContext();
        var code = $"T7{Suffix()}";
        var dept = new Department { Code = code, Name = $"Phòng kiểm thử {code}" };
        ctx.Departments.Add(dept);
        await ctx.SaveChangesAsync();
        _hash ??= new PasswordHasher<User>().HashPassword(new User(), DevSeeder.DemoPassword);
        var users = Enumerable.Range(1, count).Select(i => new User
        {
            EmployeeCode = $"{code}{i:00}", Username = $"{code.ToLowerInvariant()}.{i:00}", FullName = $"Nhân viên {code} {i:00}",
            Email = $"{code.ToLowerInvariant()}.{i:00}@bravo.test", DepartmentId = dept.DepartmentId, PasswordHash = _hash,
            PasswordChangedAt = DateTime.UtcNow.AddDays(-1),
            Roles = [new UserRole { RoleCode = RoleCodes.Employee, GrantedAt = DateTime.UtcNow }],
        }).ToList();
        ctx.Users.AddRange(users);
        await ctx.SaveChangesAsync();
        return (dept.DepartmentId, users.Select(u => u.Username).ToArray());
    }

    private static async Task<int> CourseIdAsync(HttpClient tm, string code) =>
        (await tm.GetFromJsonAsync<PagedResult<CourseListItem>>("/api/courses?pageSize=200"))!.Items.Single(c => c.Code == code).CourseId;

    private static async Task<BatchListItem> OpenAsync(HttpClient tm, int? courseId, int? classId, int departmentId) =>
        await Ok<BatchListItem>(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(courseId, classId, TargetTypes.Department, [departmentId], null, DateTime.UtcNow.AddDays(10))));

    private async Task<int> UserIdAsync(string username)
    {
        await using var ctx = db.CreateContext();
        return await ctx.Users.Where(u => u.Username == username).Select(u => u.UserId).SingleAsync();
    }

    /// <summary>Lùi thời điểm ghi gần nhất để giả lập thời gian xem thực đã trôi qua.</summary>
    private async Task RewindAsync(int enrollmentId, int activityId, int seconds, int? watched = null)
    {
        await using var ctx = db.CreateContext();
        var p = await ctx.ActivityProgress.SingleAsync(x => x.EnrollmentId == enrollmentId && x.ActivityId == activityId);
        p.LastAccessAt = p.LastAccessAt!.Value.AddSeconds(-seconds);
        if (watched is not null) p.WatchedSeconds = watched;
        await ctx.SaveChangesAsync();
    }

    private static Task<HttpResponseMessage> Heartbeat(HttpClient c, int enrollmentId, int activityId, double from, double to, double pos) =>
        c.PostAsJsonAsync($"/api/learn/{enrollmentId}/activities/{activityId}/heartbeat", new HeartbeatRequest(from, to, pos));

    private static LearnActivity Act(LearnView v, string type) => v.Modules.SelectMany(m => m.Activities).Single(a => a.ActivityType == type);

    [Fact]
    public async Task S7_demo_register_self_paced_then_learn_video_and_document()
    {
        var tm = await host.LoginAsync("qldt");
        var erp = await CourseIdAsync(tm, "ERP-101");
        var (dept, users) = await NewTeamAsync(1);
        var me = await host.LoginAsync(users[0]);

        // Chưa mở cho phòng ban mới → thấy khóa nhưng không đăng ký được
        var before = (await me.GetFromJsonAsync<PagedResult<CatalogItem>>("/api/catalog?pageSize=200"))!.Items.Single(i => i.CourseId == erp);
        before.OpenForMe.Should().BeFalse();
        (await Fails(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(erp, null)), HttpStatusCode.Forbidden))
            .Should().Contain("REGISTRATION_CLOSED");

        await OpenAsync(tm, erp, null, dept);
        var open = (await me.GetFromJsonAsync<PagedResult<CatalogItem>>("/api/catalog?openOnly=true&q=tong quan"))!.Items;
        open.Should().ContainSingle(i => i.CourseId == erp && i.OpenForMe);
        var detail = (await me.GetFromJsonAsync<CatalogDetail>($"/api/catalog/{erp}"))!;
        detail.RegisterBlock.Should().BeNull();
        detail.Outline.Should().HaveCount(2);
        detail.Classes.Should().BeEmpty();
        (await Fails(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(erp, 1)), HttpStatusCode.BadRequest))
            .Should().Contain("BR-02");

        var reg = await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(erp, null)));
        reg.DueDate.Should().Be(Today.AddDays(30)); // DefaultCompletionDays của phiên bản
        (await Fails(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(erp, null)), HttpStatusCode.Conflict))
            .Should().Contain("ALREADY_ENROLLED");
        (await me.GetFromJsonAsync<CatalogDetail>($"/api/catalog/{erp}"))!.RegisterBlock.Should().NotBeNull();

        var mine = (await me.GetFromJsonAsync<List<MyCourseItem>>("/api/my/courses?status=ACTIVE"))!;
        mine.Should().ContainSingle(c => c.EnrollmentId == reg.EnrollmentId && c.SourceLabel == "Tự đăng ký" && c.Status == EnrollmentStatus.NotStarted);
        var e = reg.EnrollmentId;

        // Trang học: quiz bị khóa bởi tiên quyết (FR04-03)
        var view = (await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!;
        var video = Act(view, ActivityTypes.Video);
        var doc = Act(view, ActivityTypes.Document);
        var quiz = Act(view, ActivityTypes.Quiz);
        quiz.LockReason.Should().Contain(video.Title);
        view.ResumeActivityId.Should().Be(video.ActivityId);
        var row = mine.Single(c => c.EnrollmentId == e);
        row.Next!.ActivityId.Should().Be(video.ActivityId); // Tổng quan và trang học cùng một "bài kế tiếp"
        row.CategoryName.Should().NotBeEmpty();
        (row.CompletedRequiredCount, row.RequiredCount).Should().Be((0, view.Enrollment.RequiredCount));
        (await Fails(await me.PostAsync($"/api/learn/{e}/activities/{quiz.ActivityId}/open", null), HttpStatusCode.Conflict))
            .Should().Contain("ACTIVITY_LOCKED");

        var opened = await Ok<ActivityState>(await me.PostAsync($"/api/learn/{e}/activities/{video.ActivityId}/open", null));
        opened.EnrollmentStatus.Should().Be(EnrollmentStatus.InProgress);

        // Tua tới không được tính; xem liên tục được tính theo thời gian thực
        (await Ok<ActivityState>(await Heartbeat(me, e, video.ActivityId, 300, 310, 310))).Progress.WatchedSeconds.Should().Be(0);
        await RewindAsync(e, video.ActivityId, 10);
        (await Ok<ActivityState>(await Heartbeat(me, e, video.ActivityId, 0, 10, 10))).Progress.WatchedSeconds.Should().Be(10);
        await RewindAsync(e, video.ActivityId, 10);
        var burst = await Ok<ActivityState>(await Heartbeat(me, e, video.ActivityId, 10, 900, 123));
        burst.Progress.WatchedSeconds.Should().BeInRange(10, 40); // chỉ phần tương ứng ~10 giây thực
        burst.ActivityCompleted.Should().BeFalse();

        // Đóng trình duyệt, đăng nhập lại: tiếp tục đúng vị trí (AT-07)
        var again = await host.LoginAsync(users[0]);
        var resumed = (await again.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!;
        resumed.ResumeActivityId.Should().Be(video.ActivityId);
        Act(resumed, ActivityTypes.Video).Progress.LastPositionSec.Should().Be(123);

        // Xem nối liền tới 90% → hoàn thành video, mở khóa quiz
        await RewindAsync(e, video.ActivityId, 10, watched: 800);
        var done = await Ok<ActivityState>(await Heartbeat(again, e, video.ActivityId, 800, 815, 815));
        done.ActivityCompleted.Should().BeTrue();
        done.Progress.WatchPercent.Should().BeGreaterThanOrEqualTo(90);
        Act((await again.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!, ActivityTypes.Quiz).LockReason.Should().BeNull();

        // Tài liệu cần xác nhận đọc: mở chưa phải là hoàn thành (FR04-04)
        (await Ok<ActivityState>(await again.PostAsync($"/api/learn/{e}/activities/{doc.ActivityId}/open", null))).ActivityCompleted.Should().BeFalse();
        var read = await Ok<ActivityState>(await again.PostAsync($"/api/learn/{e}/activities/{doc.ActivityId}/confirm-read", null));
        read.ActivityCompleted.Should().BeTrue();
        read.EnrollmentProgress.Should().Be(66.67m);
        read.EnrollmentStatus.Should().Be(EnrollmentStatus.InProgress); // quiz bắt buộc chưa đạt → chưa hoàn thành (AT-08)

        // Người khác không xem được việc học của mình
        var binh = await host.LoginAsync("nv.binh");
        (await binh.GetAsync($"/api/learn/{e}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await binh.PostAsJsonAsync($"/api/learn/{e}/activities/{video.ActivityId}/heartbeat", new HeartbeatRequest(0, 1, 1)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Quiz đạt (Sprint 8 sẽ ghi qua QuizAttempts) → thao tác kế tiếp công nhận hoàn thành khóa
        await using (var ctx = db.CreateContext())
        {
            var version = await ctx.Enrollments.Where(x => x.EnrollmentId == e).Select(x => x.CourseVersionId).SingleAsync();
            ctx.ActivityProgress.Add(new ActivityProgress
            {
                EnrollmentId = e, ActivityId = quiz.ActivityId, CourseVersionId = version, Status = ProgressStatus.Completed,
                BestScore = 100, CompletedAt = DateTime.UtcNow, LastAccessAt = DateTime.UtcNow,
            });
            await ctx.SaveChangesAsync();
        }
        var finished = await Ok<ActivityState>(await again.PostAsync($"/api/learn/{e}/activities/{doc.ActivityId}/open", null));
        finished.CourseCompleted.Should().BeTrue();
        finished.EnrollmentStatus.Should().Be(EnrollmentStatus.Completed);
        var doneList = (await again.GetFromJsonAsync<List<MyCourseItem>>("/api/my/courses?status=DONE"))!;
        doneList.Should().ContainSingle(c => c.EnrollmentId == e && c.Result == EnrollmentResults.Passed && c.ProgressPercent == 100);
    }

    /// <summary>
    /// Trang học gửi các yêu cầu song song: rời video thì gửi nhịp cuối cùng lúc mở hoạt động kế tiếp. Không yêu cầu nào được báo
    /// trùng và tiến độ ghi danh phải tính đủ cả hai hoạt động (lỗi do E2E AD04 phát hiện).
    /// </summary>
    [Fact]
    public async Task Parallel_progress_requests_of_one_learner_are_serialized()
    {
        var tm = await host.LoginAsync("qldt");
        var erp = await CourseIdAsync(tm, "ERP-101");
        var (dept, users) = await NewTeamAsync(6);
        await OpenAsync(tm, erp, null, dept);
        foreach (var user in users)
        {
            var me = await host.LoginAsync(user);
            var e = (await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(erp, null)))).EnrollmentId;
            var view = (await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!;
            var video = Act(view, ActivityTypes.Video).ActivityId;
            var doc = Act(view, ActivityTypes.Document).ActivityId;

            // Dòng tiến độ chưa có, nhiều yêu cầu cùng tạo
            var opens = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => me.PostAsync($"/api/learn/{e}/activities/{video}/open", null)));
            foreach (var r in opens) await Ok<ActivityState>(r);

            // Nhịp cuối làm video hoàn thành cùng lúc với mở và xác nhận đọc tài liệu
            await RewindAsync(e, video, 30, watched: 800);
            var parallel = await Task.WhenAll(
                Heartbeat(me, e, video, 800, 830, 830),
                me.PostAsync($"/api/learn/{e}/activities/{doc}/open", null),
                me.PostAsync($"/api/learn/{e}/activities/{doc}/confirm-read", null));
            foreach (var r in parallel) await Ok<ActivityState>(r);
            (await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!.Enrollment.ProgressPercent.Should().Be(66.67m);
        }
    }

    [Fact]
    public async Task Fifty_employees_register_concurrently_for_class_with_five_seats()
    {
        var tm = await host.LoginAsync("qldt");
        var tk = (await tm.GetFromJsonAsync<List<ClassSource>>("/api/classes/sources"))!.Single(s => s.CourseCode == "TK-201");
        var start = Today.AddDays(150 + Random.Shared.Next(0, 300));
        var cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync("/api/classes",
            new CreateClassRequest(tk.CourseVersionId, $"TK7-{Suffix()}", "Lớp kiểm thử S7", start, start.AddDays(5), 5)));
        var minh = await UserIdAsync("gv.minh");
        cls = await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/instructors", new SetClassInstructorsRequest([new(minh, true)])));
        var day = 0;
        foreach (var a in cls.SessionActivities)
        {
            var from = start.AddDays(day++).ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc) - ClassRules.LocalOffset;
            cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
                new SessionRequest(a.ActivityId, minh, from, from.AddHours(1), "Phòng S7", null, null)));
        }
        var (dept, users) = await NewTeamAsync(51);
        var openBatch = await OpenAsync(tm, null, cls.ClassId, dept);

        var clients = await Task.WhenAll(users.Take(50).Select(u => host.LoginAsync(u)));
        var blended = await Fails(await clients[0].PostAsJsonAsync("/api/catalog/register", new RegisterRequest(tk.CourseId, null)), HttpStatusCode.BadRequest);
        blended.Should().Contain("CLASS_REQUIRED");
        var detail = (await clients[0].GetFromJsonAsync<CatalogDetail>($"/api/catalog/{tk.CourseId}"))!;
        detail.Classes.Should().ContainSingle(c => c.ClassId == cls.ClassId && c.SeatsLeft == 5 && c.Sessions.Length == cls.SessionActivities.Length);

        // AT-06, NFR-P03: 50 người cùng bấm đăng ký lớp còn 5 chỗ
        var results = await Task.WhenAll(clients.Select(c => c.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(tk.CourseId, cls.ClassId))));
        results.Count(r => r.IsSuccessStatusCode).Should().Be(5);
        var rejected = results.Where(r => !r.IsSuccessStatusCode).ToList();
        rejected.Should().HaveCount(45).And.OnlyContain(r => r.StatusCode == HttpStatusCode.Conflict);
        (await rejected[0].Content.ReadAsStringAsync()).Should().Contain("CLASS_FULL");

        await using (var ctx = db.CreateContext())
        {
            (await ctx.Classes.Where(c => c.ClassId == cls.ClassId).Select(c => c.EnrolledCount).SingleAsync()).Should().Be(5);
            (await ctx.Enrollments.CountAsync(x => x.ClassId == cls.ClassId && x.Source == EnrollmentSources.Self)).Should().Be(5);
        }
        var late = await host.LoginAsync(users[50]);
        (await late.GetFromJsonAsync<CatalogDetail>($"/api/catalog/{tk.CourseId}"))!.Classes.Single(c => c.ClassId == cls.ClassId).SeatsLeft.Should().Be(0);

        // Đóng đăng ký không hủy người đã đăng ký; người mới không đăng ký được nữa
        (await tm.PostAsJsonAsync($"/api/assignments/batches/{openBatch.BatchId}/cancel", new CancelBatchRequest("Đủ học viên"))).EnsureSuccessStatusCode();
        await using (var ctx = db.CreateContext())
        {
            (await ctx.Enrollments.CountAsync(x => x.ClassId == cls.ClassId && x.Status == EnrollmentStatus.NotStarted)).Should().Be(5);
            (await ctx.Classes.Where(c => c.ClassId == cls.ClassId).Select(c => c.EnrolledCount).SingleAsync()).Should().Be(5);
        }
        (await Fails(await late.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(tk.CourseId, cls.ClassId)), HttpStatusCode.Forbidden))
            .Should().Contain("REGISTRATION_CLOSED");

        // Học viên lớp thấy nhãn nguồn đúng trong danh sách ghi danh của QLĐT
        var list = (await tm.GetFromJsonAsync<PagedResult<EnrollmentListItem>>($"/api/enrollments?classId={cls.ClassId}"))!;
        list.Items.Should().HaveCount(5).And.OnlyContain(i => i.SourceLabel == "Tự đăng ký");
    }

    [Fact]
    public async Task Tasks_withdrawn_enrollment_and_role_checks()
    {
        // nv.an: chương trình ONB-TK trong dữ liệu mẫu — SQL-101 công nhận từ lần tự học trước (BR-16)
        var an = await host.LoginAsync("nv.an");
        var tasks = (await an.GetFromJsonAsync<MyTasks>("/api/my/tasks"))!;
        var onb = tasks.Paths.Single(p => p.Code == "ONB-TK");
        var sql = onb.Courses.Single(c => c.Code == "SQL-101");
        sql.IsPassed.Should().BeTrue();
        sql.IsRecognizedFromOther.Should().BeTrue();
        var erp = onb.Courses.Single(c => c.Code == "ERP-101");
        erp.IsPassed.Should().BeFalse();
        erp.CurrentEnrollmentId.Should().NotBeNull();
        onb.Courses.Single(c => c.Code == "TK-201").PrerequisiteCode.Should().Be("ERP-101");
        onb.RequiredCount.Should().Be(3);
        onb.PassedRequiredCount.Should().Be(1);

        // Self-paced SQL-101 mở cho toàn công ty (dữ liệu mẫu): đăng ký, bị QLĐT rút → không còn truy cập, đăng ký lại được
        var (_, users) = await NewTeamAsync(1);
        var me = await host.LoginAsync(users[0]);
        var tm = await host.LoginAsync("qldt");
        var sqlId = await CourseIdAsync(tm, "SQL-101");
        var reg = await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(sqlId, null)));
        (await me.GetFromJsonAsync<MyTasks>("/api/my/tasks"))!.Paths.Should().BeEmpty();
        (await tm.PostAsJsonAsync($"/api/enrollments/{reg.EnrollmentId}/cancel",
            new CancelEnrollmentRequest(EnrollmentStatus.Withdrawn, "Nhân viên xin rút"))).EnsureSuccessStatusCode();
        (await Fails(await me.GetAsync($"/api/learn/{reg.EnrollmentId}"), HttpStatusCode.Forbidden)).Should().Contain("ENROLLMENT_INACTIVE");
        (await me.GetFromJsonAsync<List<MyCourseItem>>("/api/my/courses?status=ENDED"))!.Should().ContainSingle(c => c.EnrollmentId == reg.EnrollmentId);
        var again = await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(sqlId, null)));
        again.EnrollmentId.Should().NotBe(reg.EnrollmentId);

        // Tài khoản không có vai trò nhân viên không dùng khu học tập
        var admin = await host.LoginAsync("admin");
        (await admin.GetAsync("/api/catalog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await admin.GetAsync("/api/my/tasks")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
