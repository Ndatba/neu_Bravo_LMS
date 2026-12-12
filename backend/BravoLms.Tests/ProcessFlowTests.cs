using System.Net;
using System.Net.Http.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Data.Seed;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Courses;
using BravoLms.Api.Features.Learning;
using BravoLms.Api.Features.Platform;
using BravoLms.Api.Features.Reports;
using BravoLms.Api.Features.Training;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Tests;

/// <summary>
/// Các điểm nối giữa 5 quy trình: hết lượt kiểm tra mà chưa đạt, khóa tiên quyết trong chương trình, lớp quá ngày kết thúc,
/// thông báo mở đăng ký và thông báo chấm bài dẫn đúng trang.
/// </summary>
[Collection("db")]
public class ProcessFlowTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
    private static DateOnly Today => ClassRules.Today(DateTime.UtcNow);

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

    private async Task<(int DepartmentId, User[] Users)> NewTeamAsync(int count)
    {
        await using var ctx = db.CreateContext();
        var code = $"PF{Suffix()}";
        var dept = new Department { Code = code, Name = $"Phòng kiểm thử {code}" };
        ctx.Departments.Add(dept);
        await ctx.SaveChangesAsync();
        var hash = new PasswordHasher<User>().HashPassword(new User(), DevSeeder.DemoPassword);
        var users = Enumerable.Range(1, count).Select(i => new User
        {
            EmployeeCode = $"{code}{i:00}", Username = $"{code.ToLowerInvariant()}.{i:00}", FullName = $"Nhân viên {code} {i:00}",
            Email = $"{code.ToLowerInvariant()}.{i:00}@bravo.test", DepartmentId = dept.DepartmentId, PasswordHash = hash,
            PasswordChangedAt = DateTime.UtcNow.AddDays(-1),
            Roles = [new UserRole { RoleCode = RoleCodes.Employee, GrantedAt = DateTime.UtcNow }],
        }).ToArray();
        ctx.Users.AddRange(users);
        await ctx.SaveChangesAsync();
        return (dept.DepartmentId, users);
    }

    private static async Task<int> CourseIdAsync(HttpClient tm, string code) =>
        (await tm.GetFromJsonAsync<PagedResult<CourseListItem>>("/api/courses?pageSize=200"))!.Items.Single(c => c.Code == code).CourseId;

    private static async Task OpenAsync(HttpClient tm, int? courseId, int? classId, int departmentId, DateTime? from = null) =>
        await Ok<BatchListItem>(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(courseId, classId, TargetTypes.Department, [departmentId], from, DateTime.UtcNow.AddDays(10))));

    private static LearnActivity Act(LearnView v, string type) => v.Modules.SelectMany(m => m.Activities).Single(a => a.ActivityType == type);

    private async Task CompleteAsync(int enrollmentId, params int[] activityIds)
    {
        await using var ctx = db.CreateContext();
        var versionId = await ctx.Enrollments.Where(x => x.EnrollmentId == enrollmentId).Select(x => x.CourseVersionId).SingleAsync();
        ctx.ActivityProgress.AddRange(activityIds.Select(id => new ActivityProgress
        {
            EnrollmentId = enrollmentId, ActivityId = id, CourseVersionId = versionId, Status = ProgressStatus.Completed,
            CompletedAt = DateTime.UtcNow, LastAccessAt = DateTime.UtcNow,
        }));
        await ctx.SaveChangesAsync();
    }

    /// <summary>Nộp các lần làm không đạt; lần đầu đúng một câu (33,33 điểm), các lần sau bỏ trống.</summary>
    private async Task FailQuizAsync(HttpClient me, int enrollmentId, int quizId, int times)
    {
        for (var i = 0; i < times; i++)
        {
            var at = await Ok<AttemptView>(await me.PostAsync($"/api/learn/{enrollmentId}/activities/{quizId}/quiz/attempts", null));
            AnswerInput[] answers = [];
            if (i == 0)
            {
                await using var ctx = db.CreateContext();
                var q = await ctx.Questions.FirstAsync(x => x.ActivityId == quizId && x.QuestionType == QuestionTypes.Single);
                answers = [new(q.QuestionId, QuestionRules.FromJson(q.OptionsJson).Where(o => o.IsCorrect).Select(o => o.Key).ToArray())];
            }
            (await Ok<AttemptView>(await me.PostAsJsonAsync($"/api/learn/attempts/{at.AttemptId}/submit", new SaveAnswersRequest(answers))))
                .Passed.Should().BeFalse();
        }
    }

    [Fact(DisplayName = "Hết lượt quiz mà chưa đạt: giữ điểm cao nhất, học tiếp phần còn lại rồi kết thúc chưa đạt; đăng ký học lại được")]
    public async Task Exhausted_quiz_keeps_best_score_and_closes_self_paced_course()
    {
        var tm = await host.LoginAsync("qldt");
        var erp = await CourseIdAsync(tm, "ERP-101");
        var (dept, users) = await NewTeamAsync(1);
        await OpenAsync(tm, erp, null, dept);
        var me = await host.LoginAsync(users[0].Username);
        var e = (await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(erp, null)))).EnrollmentId;
        var view = (await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!;
        var (video, doc, quiz) = (Act(view, ActivityTypes.Video), Act(view, ActivityTypes.Document), Act(view, ActivityTypes.Quiz));
        await CompleteAsync(e, video.ActivityId);

        await FailQuizAsync(me, e, quiz.ActivityId, 2);
        (await me.GetFromJsonAsync<QuizOverview>($"/api/learn/{e}/activities/{quiz.ActivityId}/quiz"))!.StartBlock.Should().BeNull(); // còn 1 lượt
        await FailQuizAsync(me, e, quiz.ActivityId, 1);

        // Còn tài liệu bắt buộc: chưa kết thúc khóa, không gợi ý quay lại bài đã hết lượt
        var overview = (await me.GetFromJsonAsync<QuizOverview>($"/api/learn/{e}/activities/{quiz.ActivityId}/quiz"))!;
        overview.BestScore.Should().Be(33.33m);
        overview.Passed.Should().BeFalse();
        overview.StartBlock.Should().Contain("33").And.Contain("học tiếp");
        view = (await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!;
        view.Enrollment.Status.Should().Be(EnrollmentStatus.InProgress);
        view.ResumeActivityId.Should().Be(doc.ActivityId);
        (await me.GetFromJsonAsync<List<MyCourseItem>>("/api/my/courses?status=ACTIVE"))!.Single().Next!.ActivityId.Should().Be(doc.ActivityId);

        if (doc.RequireReadConfirm) await Ok<ActivityState>(await me.PostAsync($"/api/learn/{e}/activities/{doc.ActivityId}/confirm-read", null));
        else await Ok<ActivityState>(await me.PostAsync($"/api/learn/{e}/activities/{doc.ActivityId}/open", null));

        await using (var ctx = db.CreateContext())
        {
            (await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == e)).Should().Match<Enrollment>(x => x.Status == EnrollmentStatus.Closed
                && x.Result == EnrollmentResults.Failed && x.FinalScore == 33.33m && x.FinalizedAt != null && x.FinalizedBy == null && x.CompletedAt == null);
            (await ctx.AuditLogs.CountAsync(a => a.Action == "ENROLLMENT_AUTO_CLOSE" && a.EntityId == e)).Should().Be(1);
            (await ctx.Notifications.CountAsync(n => n.UserId == users[0].UserId && n.RefId == e && n.Title.Contains("chưa đạt"))).Should().Be(1);
        }
        // Không còn kẹt: đăng ký học lại từ đầu
        (await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(erp, null)))).EnrollmentId.Should().NotBe(e);
    }

    [Fact(DisplayName = "Chương trình: khóa sau bị chặn tới khi đạt khóa tiên quyết; đã bắt đầu học thì không khóa ngược")]
    public async Task Path_prerequisite_blocks_next_course()
    {
        var tm = await host.LoginAsync("qldt");
        var (sql, erp) = (await CourseIdAsync(tm, "SQL-101"), await CourseIdAsync(tm, "ERP-101"));
        var (dept, users) = await NewTeamAsync(2);
        var p = await Ok<PathDetail>(await tm.PostAsJsonAsync("/api/learning-paths", new CreatePathRequest($"PF-{Suffix()}", "Chương trình có tiên quyết", null, 30)));
        await Ok<PathDetail>(await tm.PutAsJsonAsync($"/api/learning-paths/{p.LearningPathId}/courses",
            new SetPathCoursesRequest([new PathCourseItem(sql), new PathCourseItem(erp, PrerequisiteCourseId: sql)])));
        await Ok<PathDetail>(await tm.PostAsync($"/api/learning-paths/{p.LearningPathId}/activate", null));

        // Người thứ hai đã học ERP-101 trước khi được giao chương trình
        await OpenAsync(tm, erp, null, dept);
        var early = await host.LoginAsync(users[1].Username);
        var earlyId = (await Ok<RegisterResult>(await early.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(erp, null)))).EnrollmentId;
        var video = Act((await early.GetFromJsonAsync<LearnView>($"/api/learn/{earlyId}"))!, ActivityTypes.Video);
        await Ok<ActivityState>(await early.PostAsync($"/api/learn/{earlyId}/activities/{video.ActivityId}/open", null));

        await Ok<AssignResult>(await tm.PostAsJsonAsync("/api/assignments",
            new AssignRequest(null, null, p.LearningPathId, TargetTypes.User, users.Select(u => u.UserId).ToArray(), null, null)));

        async Task<TaskPathCourse> Erp(HttpClient c) => (await c.GetFromJsonAsync<MyTasks>("/api/my/tasks"))!.Paths.Single().Courses.Single(x => x.CourseId == erp);
        (await Erp(early)).IsLocked.Should().BeFalse();
        await Ok<ActivityState>(await early.PostAsync($"/api/learn/{earlyId}/activities/{video.ActivityId}/open", null));

        var me = await host.LoginAsync(users[0].Username);
        var locked = await Erp(me);
        locked.IsLocked.Should().BeTrue();
        locked.Waiting.Should().Contain("SQL-101");
        var e = locked.CurrentEnrollmentId!.Value;
        (await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!.Modules.SelectMany(m => m.Activities).Should().OnlyContain(a => a.LockReason!.Contains("SQL-101"));
        (await Fails(await me.PostAsync($"/api/learn/{e}/activities/{video.ActivityId}/open", null), HttpStatusCode.Conflict)).Should().Contain("ACTIVITY_LOCKED");
        (await me.GetFromJsonAsync<List<MyCourseItem>>("/api/my/courses"))!.Single(c => c.EnrollmentId == e)
            .Should().Match<MyCourseItem>(c => c.LockReason!.Contains("SQL-101") && c.Next == null);

        // Đạt SQL-101 → mở khóa ngay, không cần thao tác nào của QLĐT
        await using (var ctx = db.CreateContext())
        {
            var s = await ctx.Enrollments.SingleAsync(x => x.UserId == users[0].UserId && x.CourseId == sql);
            (s.Status, s.Result, s.ProgressPercent) = (EnrollmentStatus.Completed, EnrollmentResults.Passed, 100);
            s.StartedAt = s.CompletedAt = DateTime.UtcNow;
            await ctx.SaveChangesAsync();
        }
        (await Erp(me)).IsLocked.Should().BeFalse();
        await Ok<ActivityState>(await me.PostAsync($"/api/learn/{e}/activities/{video.ActivityId}/open", null));
    }

    [Fact(DisplayName = "Mở đăng ký: báo người thuộc đối tượng chưa học khóa này, bấm vào ra trang đăng ký")]
    public async Task Opening_registration_notifies_audience()
    {
        var tm = await host.LoginAsync("qldt");
        var erp = await CourseIdAsync(tm, "ERP-101");
        var (dept, users) = await NewTeamAsync(2);
        var first = await host.LoginAsync(users[0].Username);
        await OpenAsync(tm, erp, null, dept);
        var note = (await first.GetFromJsonAsync<NotificationPage>("/api/notifications"))!.Items.Single();
        note.Title.Should().StartWith("Mở đăng ký khóa ERP-101");
        note.Link.Should().Be($"/explore/{erp}");
        await Ok<RegisterResult>(await first.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(erp, null)));

        await OpenAsync(tm, erp, null, dept, DateTime.UtcNow.AddDays(2));
        await using var ctx = db.CreateContext();
        (await ctx.Notifications.CountAsync(n => n.UserId == users[0].UserId)).Should().Be(1); // đang học: không báo lại
        (await ctx.Notifications.Where(n => n.UserId == users[1].UserId).OrderBy(n => n.NotificationId).Select(n => n.Content).LastAsync())
            .Should().StartWith("Mở từ");
    }

    [Fact(DisplayName = "Lớp đang diễn ra đã qua ngày kết thúc nằm trong việc cần xử lý; hôm nay là ngày cuối thì chưa")]
    public async Task Overdue_class_is_in_work_queue()
    {
        var tm = await host.LoginAsync("qldt");
        var source = (await tm.GetFromJsonAsync<List<ClassSource>>("/api/classes/sources"))!.Single(s => s.CourseCode == "TK-201");
        var start = Today.AddDays(700);
        var cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync("/api/classes",
            new CreateClassRequest(source.CourseVersionId, $"PF-{Suffix()}", "Lớp quá ngày", start, start.AddDays(5), 10)));

        async Task<bool> Listed()
        {
            var page = (await tm.GetFromJsonAsync<PagedResult<ClassListItem>>("/api/classes?needsFinalize=true&pageSize=200"))!;
            (await tm.GetFromJsonAsync<WorkQueue>("/api/reports/work-queue"))!.ClassesToFinalize.Should().Be(page.Total);
            return page.Items.Any(c => c.ClassId == cls.ClassId);
        }
        async Task Set(string status, DateOnly end)
        {
            await using var ctx = db.CreateContext();
            await ctx.Classes.Where(c => c.ClassId == cls.ClassId).ExecuteUpdateAsync(u => u
                .SetProperty(c => c.Status, status).SetProperty(c => c.StartDate, Today.AddDays(-10)).SetProperty(c => c.EndDate, end));
        }
        await Set(ClassStatus.InProgress, Today);
        (await Listed()).Should().BeFalse();
        await Set(ClassStatus.InProgress, Today.AddDays(-1));
        (await Listed()).Should().BeTrue();
        await Set(ClassStatus.Cancelled, Today.AddDays(-1));
        (await Listed()).Should().BeFalse();
    }

    [Fact(DisplayName = "Thông báo chấm bài: người chấm về trang Chấm bài, học viên về Khóa đào tạo của tôi")]
    public async Task Grade_notification_links_by_recipient()
    {
        var title = $"Có bài nộp mới {Suffix()}";
        await using (var ctx = db.CreateContext())
        {
            var gv = await ctx.Users.SingleAsync(u => u.Username == "gv.minh");
            var other = await ctx.Enrollments.Where(e => e.UserId != gv.UserId).FirstAsync();
            ctx.Notifications.AddRange(new[] { gv.UserId, other.UserId }.Select(id => new Notification
            {
                UserId = id, Type = NotificationTypes.Grade, Title = title, RefType = NotificationRefs.Enrollment, RefId = other.EnrollmentId,
                CreatedAt = DateTime.UtcNow,
            }));
            await ctx.SaveChangesAsync();
            var owner = await ctx.Users.Where(u => u.UserId == other.UserId).Select(u => u.Username).SingleAsync();
            async Task<string?> LinkFor(string username) => (await (await host.LoginAsync(username)).GetFromJsonAsync<NotificationPage>("/api/notifications"))!
                .Items.First(n => n.Title == title).Link;
            (await LinkFor("gv.minh")).Should().Be("/teach/grading");
            (await LinkFor(owner)).Should().Be("/my/courses");
        }
    }

    [Fact(DisplayName = "Chọn học viên: lọc đồng thời phòng ban và chức danh, gồm phòng ban con; lọc người chưa có nội dung")]
    public async Task Learner_picker_combines_filters()
    {
        var tm = await host.LoginAsync("qldt");
        var sql = await CourseIdAsync(tm, "SQL-101");
        var (dept, users) = await NewTeamAsync(4);
        var (other, others) = await NewTeamAsync(1);
        int posA, posB;
        await using (var ctx = db.CreateContext())
        {
            var positions = Enumerable.Range(0, 2).Select(i => new Position { Code = $"PF{Suffix()}", Name = $"Chức danh {Suffix()}" }).ToArray();
            ctx.Positions.AddRange(positions);
            await ctx.SaveChangesAsync();
            (posA, posB) = (positions[0].PositionId, positions[1].PositionId);
            // Phòng thứ hai là phòng ban trực thuộc phòng thứ nhất
            await ctx.Departments.Where(d => d.DepartmentId == other).ExecuteUpdateAsync(u => u.SetProperty(d => d.ParentId, dept));
            async Task Set(int userId, int pos) => await ctx.Users.Where(u => u.UserId == userId).ExecuteUpdateAsync(u => u.SetProperty(x => x.PositionId, pos));
            await Set(users[0].UserId, posA);
            await Set(users[1].UserId, posA);
            await Set(users[2].UserId, posB);
            await Set(others[0].UserId, posA);
            // Vào làm: hôm nay, 45 ngày trước; những người còn lại chưa khai
            var today = ClassRules.LocalDate(DateTime.UtcNow);
            async Task Hired(int userId, int days) => await ctx.Users.Where(u => u.UserId == userId).ExecuteUpdateAsync(u => u.SetProperty(x => x.HireDate, today.AddDays(-days)));
            await Hired(users[0].UserId, 0);
            await Hired(users[2].UserId, 45);
        }
        async Task<int[]> Find(string query) =>
            (await tm.GetFromJsonAsync<LearnerList>($"/api/assignments/learners?{query}"))!.Items.Select(i => i.UserId).ToArray();

        (await Find($"departmentIds={dept}")).Should().HaveCount(5);
        (await Find($"departmentIds={dept}&positionIds={posA}")).Should().BeEquivalentTo([users[0].UserId, users[1].UserId, others[0].UserId]);
        (await Find($"departmentIds={other}&positionIds={posA}")).Should().Equal(others[0].UserId);
        (await Find($"departmentIds={dept}&positionIds={posA}&positionIds={posB}")).Should().HaveCount(4);
        (await Find($"departmentIds={other}&positionIds={posB}")).Should().BeEmpty();
        (await Find($"departmentIds={dept}&q={users[3].Username}")).Should().Equal(users[3].UserId);

        (await Find($"departmentIds={dept}&hiredWithinDays=30")).Should().Equal(users[0].UserId);
        (await Find($"departmentIds={dept}&hiredWithinDays=60")).Should().BeEquivalentTo([users[0].UserId, users[2].UserId]);
        (await Find($"departmentIds={dept}&hiredWithinDays=60&positionIds={posB}")).Should().Equal(users[2].UserId);

        // Giao cho 4 người chọn tay rồi lọc người chưa có khóa
        var picked = users.Select(u => u.UserId).ToArray();
        var preview = await Ok<AssignPreview>(await tm.PostAsJsonAsync("/api/assignments/preview", new AssignRequest(sql, null, null, TargetTypes.User, picked, null, null)));
        preview.TargetLabel.Should().StartWith("4 nhân viên – Phòng kiểm thử");
        await Ok<AssignResult>(await tm.PostAsJsonAsync("/api/assignments", new AssignRequest(sql, null, null, TargetTypes.User, picked, null, null)));
        (await Find($"departmentIds={dept}&courseId={sql}&withoutContent=true")).Should().Equal(others[0].UserId);
        (await tm.GetFromJsonAsync<LearnerList>($"/api/assignments/learners?departmentIds={dept}&courseId={sql}"))!.Items
            .Count(i => i.ContentState == "LEARNING").Should().Be(4);
    }
}
