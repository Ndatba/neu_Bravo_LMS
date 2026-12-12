using System.Net;
using System.Net.Http.Headers;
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
using Microsoft.Extensions.DependencyInjection;

namespace BravoLms.Tests;

/// <summary>
/// Kiểm thử tích hợp Sprint 8 (AD04): làm quiz — số lượt, xáo đề không lộ đáp án, chấm, nộp trùng, hết giờ, PL-01/PL-02 (FR04-10, FR04-11);
/// nộp và chấm bài tập theo phạm vi GV (FR04-12, FR04-13); xét và công nhận hoàn thành (FR04-17, FR04-18, AT-08, AT-09).
/// </summary>
[Collection("db")]
public class AssessmentTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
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

    private async Task<(int DepartmentId, string[] Usernames)> NewTeamAsync(int count)
    {
        await using var ctx = db.CreateContext();
        var code = $"T8{Suffix()}";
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

    private static async Task OpenAsync(HttpClient tm, int? courseId, int? classId, int departmentId) =>
        await Ok<BatchListItem>(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(courseId, classId, TargetTypes.Department, [departmentId], null, DateTime.UtcNow.AddDays(10))));

    private static LearnActivity Act(LearnView v, string type) => v.Modules.SelectMany(m => m.Activities).Single(a => a.ActivityType == type);

    /// <summary>Đánh dấu hoạt động đã hoàn thành (bỏ qua phần xem video/đọc đã kiểm ở S7).</summary>
    private async Task CompleteAsync(int enrollmentId, int courseVersionId, params int[] activityIds)
    {
        await using var ctx = db.CreateContext();
        foreach (var id in activityIds)
            ctx.ActivityProgress.Add(new ActivityProgress
            {
                EnrollmentId = enrollmentId, ActivityId = id, CourseVersionId = courseVersionId, Status = ProgressStatus.Completed,
                CompletedAt = DateTime.UtcNow, LastAccessAt = DateTime.UtcNow,
            });
        await ctx.SaveChangesAsync();
    }

    /// <summary>Đáp án đúng của từng câu, đọc thẳng từ CSDL.</summary>
    private async Task<Dictionary<int, string[]>> AnswerKeyAsync(int activityId)
    {
        await using var ctx = db.CreateContext();
        return (await ctx.Questions.Where(q => q.ActivityId == activityId).ToListAsync())
            .ToDictionary(q => q.QuestionId, q => QuestionRules.FromJson(q.OptionsJson).Where(o => o.IsCorrect).Select(o => o.Key).ToArray());
    }

    private static MultipartFormDataContent FileForm(string name, string body)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(TestFiles.For(name, body));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(file, "file", name);
        return content;
    }

    [Fact]
    public async Task S8_demo_quiz_fail_then_pass_completes_course()
    {
        var tm = await host.LoginAsync("qldt");
        var erp = await CourseIdAsync(tm, "ERP-101");
        var (dept, users) = await NewTeamAsync(1);
        await OpenAsync(tm, erp, null, dept);
        var me = await host.LoginAsync(users[0]);
        var e = (await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(erp, null)))).EnrollmentId;
        var view = (await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!;
        var video = Act(view, ActivityTypes.Video);
        var doc = Act(view, ActivityTypes.Document);
        var quiz = Act(view, ActivityTypes.Quiz);
        var quizUrl = $"/api/learn/{e}/activities/{quiz.ActivityId}/quiz";

        // AT-08: chưa xem video (tiên quyết) → không bắt đầu được
        (await Fails(await me.PostAsync($"{quizUrl}/attempts", null), HttpStatusCode.Conflict)).Should().Contain("ACTIVITY_LOCKED");
        int versionId;
        await using (var ctx = db.CreateContext())
            versionId = await ctx.Enrollments.Where(x => x.EnrollmentId == e).Select(x => x.CourseVersionId).SingleAsync();
        await CompleteAsync(e, versionId, video.ActivityId, doc.ActivityId);

        var overview = (await me.GetFromJsonAsync<QuizOverview>(quizUrl))!;
        overview.Should().Match<QuizOverview>(o => o.QuestionCount == 3 && o.MaxAttempts == 3 && o.TimeLimitMinutes == 15 && o.StartBlock == null);

        // Lần 1: đề không chứa đáp án; không mở lần thứ hai khi lần đầu chưa nộp
        var startRes = await me.PostAsync($"{quizUrl}/attempts", null);
        (await startRes.Content.ReadAsStringAsync()).Should().NotContain("\"isCorrect\":true").And.NotContain("\"isCorrect\":false")
            .And.NotContain("\"correctKeys\":[");
        var first = await Ok<AttemptView>(startRes);
        first.Questions.Should().HaveCount(3).And.OnlyContain(q => q.CorrectKeys == null && q.IsCorrect == null);
        first.Deadline.Should().BeCloseTo(first.StartedAt.AddMinutes(15), TimeSpan.FromSeconds(1));
        (await Fails(await me.PostAsync($"{quizUrl}/attempts", null), HttpStatusCode.Conflict)).Should().Contain("ATTEMPT_NOT_ALLOWED");

        var key = await AnswerKeyAsync(quiz.ActivityId);
        var single = first.Questions.First(q => q.QuestionType == QuestionTypes.Single);
        await Ok<SaveAnswersResult>(await me.PutAsJsonAsync($"/api/learn/attempts/{first.AttemptId}/answers",
            new SaveAnswersRequest([new AnswerInput(single.QuestionId, key[single.QuestionId])])));
        (await me.GetFromJsonAsync<AttemptView>($"/api/learn/attempts/{first.AttemptId}"))!.Questions
            .Single(q => q.QuestionId == single.QuestionId).Selected.Should().Equal(key[single.QuestionId]);

        // Nộp: 1/3 đúng → 33.33, trượt; chưa hiện đáp án đúng (PL-02). Hai lần nộp đồng thời chỉ chấm một lần.
        var submits = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ =>
            me.PostAsJsonAsync($"/api/learn/attempts/{first.AttemptId}/submit", new SaveAnswersRequest([]))));
        var results = await Task.WhenAll(submits.Select(Ok<AttemptView>));
        results.Should().OnlyContain(r => r.Score == 33.33m && r.Status == AttemptStatus.Submitted && r.Passed == false);
        results[0].ShowCorrectAnswers.Should().BeFalse();
        results[0].Questions.Should().OnlyContain(q => q.CorrectKeys == null && q.IsCorrect != null);
        (await Fails(await me.PutAsJsonAsync($"/api/learn/attempts/{first.AttemptId}/answers", new SaveAnswersRequest([])), HttpStatusCode.Conflict))
            .Should().Contain("ATTEMPT_CLOSED");
        await using (var ctx = db.CreateContext())
        {
            (await ctx.QuizAttempts.CountAsync(x => x.EnrollmentId == e)).Should().Be(1);
            (await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == e)).Status.Should().Be(EnrollmentStatus.InProgress); // AT-08
        }

        // Lần 2: đúng hết → 100, đạt, hiện đáp án; khóa hoàn thành đúng một lần, có thông báo (FR04-18)
        var second = await Ok<AttemptView>(await me.PostAsync($"{quizUrl}/attempts", null));
        second.AttemptNo.Should().Be(2);
        var done = await Ok<AttemptView>(await me.PostAsJsonAsync($"/api/learn/attempts/{second.AttemptId}/submit",
            new SaveAnswersRequest(second.Questions.Select(q => new AnswerInput(q.QuestionId, key[q.QuestionId])).ToArray())));
        done.Should().Match<AttemptView>(v => v.Score == 100 && v.Passed == true && v.ShowCorrectAnswers && v.CorrectCount == 3);
        done.Questions.Should().OnlyContain(q => q.CorrectKeys != null && q.IsCorrect == true);

        var mine = (await me.GetFromJsonAsync<List<MyCourseItem>>("/api/my/courses?status=DONE"))!;
        mine.Should().ContainSingle(c => c.EnrollmentId == e);
        await using (var ctx = db.CreateContext())
        {
            var en = await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == e);
            en.Should().Match<Enrollment>(x => x.Status == EnrollmentStatus.Completed && x.Result == EnrollmentResults.Passed
                && x.ProgressPercent == 100 && x.FinalScore == 100 && x.CompletedAt != null);
            (await ctx.AuditLogs.CountAsync(a => a.Action == "ENROLLMENT_COMPLETE" && a.EntityId == e)).Should().Be(1);
            (await ctx.Notifications.CountAsync(n => n.UserId == en.UserId && n.RefId == e && n.Title.Contains("hoàn thành"))).Should().Be(1);
        }

        // Lần 3 (còn lượt, PL-01): bỏ dở quá giờ → tiến trình nền đóng, chấm theo câu đã lưu; điểm cao nhất giữ 100
        var third = await Ok<AttemptView>(await me.PostAsync($"{quizUrl}/attempts", null));
        await using (var ctx = db.CreateContext())
        {
            var at = await ctx.QuizAttempts.SingleAsync(x => x.QuizAttemptId == third.AttemptId);
            at.StartedAt = at.StartedAt.AddMinutes(-16);
            await ctx.SaveChangesAsync();
        }
        using (var scope = host.Services.CreateScope())
            (await scope.ServiceProvider.GetRequiredService<QuizService>().ExpireOverdueAsync(DateTime.UtcNow, e, null, default)).Should().Be(1);
        (await Fails(await me.PutAsJsonAsync($"/api/learn/attempts/{third.AttemptId}/answers", new SaveAnswersRequest([])), HttpStatusCode.Conflict))
            .Should().Contain("ATTEMPT_CLOSED");
        var final = (await me.GetFromJsonAsync<QuizOverview>(quizUrl))!;
        final.Attempts.Select(a => a.Status).Should().Equal(AttemptStatus.Submitted, AttemptStatus.Submitted, AttemptStatus.Expired);
        final.Attempts[2].Score.Should().Be(0);
        final.Should().Match<QuizOverview>(o => o.BestScore == 100 && o.Passed && o.AttemptsUsed == 3 && o.StartBlock!.Contains("hết 3 lần"));
        (await Fails(await me.PostAsync($"{quizUrl}/attempts", null), HttpStatusCode.Conflict)).Should().Contain("ATTEMPT_NOT_ALLOWED");
        await using (var ctx = db.CreateContext())
            (await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == e)).Status.Should().Be(EnrollmentStatus.Completed);
    }

    [Fact]
    public async Task Overdue_answers_are_rejected_and_other_people_cannot_open_attempt()
    {
        var tm = await host.LoginAsync("qldt");
        var sql = await CourseIdAsync(tm, "SQL-101");
        var (dept, users) = await NewTeamAsync(2);
        await OpenAsync(tm, sql, null, dept);
        var me = await host.LoginAsync(users[0]);
        var e = (await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(sql, null)))).EnrollmentId;
        var quiz = Act((await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!, ActivityTypes.Quiz);
        var at = await Ok<AttemptView>(await me.PostAsync($"/api/learn/{e}/activities/{quiz.ActivityId}/quiz/attempts", null));

        // Giờ đọc từ CSDL phải mang Kind = Utc (JSON có "Z"), nếu không trình duyệt tính hạn nộp lệch 7 giờ và tự nộp bài
        var raw = await me.GetStringAsync($"/api/learn/attempts/{at.AttemptId}");
        raw.Should().MatchRegex("\"startedAt\":\"[^\"]+Z\"").And.MatchRegex("\"deadline\":\"[^\"]+Z\"");

        var other = await host.LoginAsync(users[1]);
        (await other.GetAsync($"/api/learn/attempts/{at.AttemptId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await other.PostAsJsonAsync($"/api/learn/attempts/{at.AttemptId}/submit", new SaveAnswersRequest([])))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var key = await AnswerKeyAsync(quiz.ActivityId);
        var q1 = at.Questions[0];
        await Ok<SaveAnswersResult>(await me.PutAsJsonAsync($"/api/learn/attempts/{at.AttemptId}/answers",
            new SaveAnswersRequest([new AnswerInput(q1.QuestionId, key[q1.QuestionId])])));
        await using (var ctx = db.CreateContext())
        {
            var row = await ctx.QuizAttempts.SingleAsync(x => x.QuizAttemptId == at.AttemptId);
            row.StartedAt = row.StartedAt.AddMinutes(-11); // 10 phút + quá thời gian chờ
            await ctx.SaveChangesAsync();
        }
        // Câu gửi sau hạn không được nhận; bài chấm theo câu đã lưu (1/2)
        var q2 = at.Questions[1];
        (await Fails(await me.PutAsJsonAsync($"/api/learn/attempts/{at.AttemptId}/answers",
            new SaveAnswersRequest([new AnswerInput(q2.QuestionId, key[q2.QuestionId])])), HttpStatusCode.Conflict)).Should().Contain("ATTEMPT_EXPIRED");
        var after = (await me.GetFromJsonAsync<AttemptView>($"/api/learn/attempts/{at.AttemptId}"))!;
        after.Should().Match<AttemptView>(v => v.Status == AttemptStatus.Expired && v.Score == 50 && v.Passed == false && !v.ShowCorrectAnswers);
    }

    [Fact]
    public async Task Assignment_submit_grade_by_scoped_instructor_and_resubmit()
    {
        var tm = await host.LoginAsync("qldt");
        var tk = (await tm.GetFromJsonAsync<List<ClassSource>>("/api/classes/sources"))!.Single(s => s.CourseCode == "TK-201");
        var start = Today.AddDays(500 + Random.Shared.Next(0, 300));
        var cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync("/api/classes",
            new CreateClassRequest(tk.CourseVersionId, $"TK8-{Suffix()}", "Lớp kiểm thử S8", start, start.AddDays(5), 10)));
        int minh;
        await using (var ctx = db.CreateContext()) minh = await ctx.Users.Where(u => u.Username == "gv.minh").Select(u => u.UserId).SingleAsync();
        cls = await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/instructors", new SetClassInstructorsRequest([new(minh, true)])));
        foreach (var a in cls.SessionActivities)
        {
            var from = start.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc) - ClassRules.LocalOffset;
            cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
                new SessionRequest(a.ActivityId, minh, from, from.AddHours(1), "Phòng S8", null, null)));
        }
        var (dept, users) = await NewTeamAsync(1);
        await OpenAsync(tm, null, cls.ClassId, dept);
        var me = await host.LoginAsync(users[0]);
        var e = (await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(tk.CourseId, cls.ClassId)))).EnrollmentId;
        var assign = Act((await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!, ActivityTypes.Assignment);
        var url = $"/api/learn/{e}/activities/{assign.ActivityId}/submissions";

        var ov = (await me.GetFromJsonAsync<AssignmentOverview>(url))!;
        ov.DueDate.Should().Be(start.AddDays(7)); // ngày bắt đầu lớp + DueOffsetDays
        ov.SubmitBlock.Should().BeNull();
        (await Fails(await me.PostAsync(url, FileForm("virus.exe", "x")), HttpStatusCode.BadRequest)).Should().NotBeEmpty(); // PL-06
        ov = await Ok<AssignmentOverview>(await me.PostAsync(url, FileForm("bai-tap.pdf", "lan 1")));
        ov.Submissions.Should().ContainSingle(s => s.SubmissionNo == 1 && s.Status == SubmissionStatus.Submitted && !s.IsLate);
        var sub1 = ov.Submissions[0].SubmissionId;
        // Trang học: tab Đánh giá thấy hạn, số lần nộp, đang chờ chấm; tab Lịch học thấy giảng viên
        var view = (await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!;
        Act(view, ActivityTypes.Assignment).Assessment.Should().Match<LearnAssessment>(x =>
            x.DueDate == start.AddDays(7) && x.Count == 1 && x.IsWaiting && x.LastAt != null);
        view.Modules.SelectMany(m => m.Activities).SelectMany(x => x.Sessions).Should().NotBeEmpty().And.OnlyContain(x => x.InstructorName != "");
        view.Enrollment.ClassStart.Should().Be(start);
        (await (await me.GetAsync($"/api/learn/submissions/{sub1}/file")).Content.ReadAsStringAsync()).Should().Be("%PDF-1.4\nlan 1");

        // GV ngoài phạm vi (gv.lan phụ trách ERP/SQL) không thấy, không chấm được; GV lớp thì được
        var lan = await host.LoginAsync("gv.lan");
        (await lan.GetFromJsonAsync<PagedResult<GradingRow>>($"/api/grading/submissions?classId={cls.ClassId}"))!.Total.Should().Be(0);
        (await lan.PutAsJsonAsync($"/api/grading/submissions/{sub1}/grade", new GradeRequest(90, null))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await me.GetAsync($"/api/grading/submissions")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var gv = await host.LoginAsync("gv.minh");
        var list = (await gv.GetFromJsonAsync<PagedResult<GradingRow>>($"/api/grading/submissions?classId={cls.ClassId}&status=SUBMITTED"))!;
        list.Items.Should().ContainSingle(r => r.SubmissionId == sub1 && r.ClassCode == cls.Code && r.PassScore == 70);
        (await Fails(await gv.PutAsJsonAsync($"/api/grading/submissions/{sub1}/grade", new GradeRequest(101, null)), HttpStatusCode.BadRequest))
            .Should().Contain("SCORE_OUT_OF_RANGE");
        var graded = await Ok<GradingRow>(await gv.PutAsJsonAsync($"/api/grading/submissions/{sub1}/grade", new GradeRequest(60, "Thiếu phiếu nhập thứ 3")));
        graded.Should().Match<GradingRow>(r => r.Status == SubmissionStatus.Graded && r.Score == 60);

        // 60 < 70: chưa đạt; học viên thấy điểm, nhận xét; nộp lại (AllowResubmit)
        ov = (await me.GetFromJsonAsync<AssignmentOverview>(url))!;
        ov.Should().Match<AssignmentOverview>(o => o.BestScore == 60 && !o.Passed && o.SubmitBlock == null);
        Act((await me.GetFromJsonAsync<LearnView>($"/api/learn/{e}"))!, ActivityTypes.Assignment).Assessment!.IsWaiting.Should().BeFalse();
        ov.Submissions.Single().Feedback.Should().Be("Thiếu phiếu nhập thứ 3");
        ov = await Ok<AssignmentOverview>(await me.PostAsync(url, FileForm("bai-tap-v2.pdf", "lan 2")));
        var sub2 = ov.Submissions.Single(s => s.SubmissionNo == 2).SubmissionId;
        await Ok<GradingRow>(await gv.PutAsJsonAsync($"/api/grading/submissions/{sub2}/grade", new GradeRequest(85, "Đạt")));
        await Ok<GradingRow>(await gv.PutAsJsonAsync($"/api/grading/submissions/{sub2}/grade", new GradeRequest(88.5m, "Đạt, trình bày tốt")));

        await using (var ctx = db.CreateContext())
        {
            var p = await ctx.ActivityProgress.SingleAsync(x => x.EnrollmentId == e && x.ActivityId == assign.ActivityId);
            p.Should().Match<ActivityProgress>(x => x.Status == ProgressStatus.Completed && x.BestScore == 88.5m);
            (await ctx.AuditLogs.CountAsync(a => a.Action == "SUBMISSION_REGRADE" && a.EntityId == sub2)).Should().Be(1);
            var en = await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == e);
            // AT-09: buổi học bắt buộc chưa có kết quả tham dự → chưa công nhận hoàn thành
            en.Status.Should().Be(EnrollmentStatus.InProgress);
            en.Result.Should().BeNull();
            (await ctx.Notifications.CountAsync(n => n.UserId == en.UserId && n.Type == NotificationTypes.Grade)).Should().Be(3);
            (await ctx.Notifications.CountAsync(n => n.UserId == minh && n.Type == NotificationTypes.Grade && n.RefId == e)).Should().Be(2);
        }
    }
}
