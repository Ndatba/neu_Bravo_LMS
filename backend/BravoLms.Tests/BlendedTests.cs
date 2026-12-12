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

namespace BravoLms.Tests;

/// <summary>
/// Kiểm thử tích hợp Sprint 9 (AD05): lịch học (FR04-06), điểm danh chỉ học viên của lớp (FR04-15, BR-08, AT-10),
/// xét hoàn thành Blended theo tham dự (AT-09), theo dõi lớp (FR04-16), chốt kết quả (FR04-19), tiến độ chương trình
/// dùng chung khóa (FR04-20, AT-15) và nhắc hạn.
/// </summary>
[Collection("db")]
public class BlendedTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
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

    private async Task<(int DepartmentId, string[] Usernames, int[] UserIds)> NewTeamAsync(int count)
    {
        await using var ctx = db.CreateContext();
        var code = $"T9{Suffix()}";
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
        return (dept.DepartmentId, users.Select(u => u.Username).ToArray(), users.Select(u => u.UserId).ToArray());
    }

    private async Task<int> UserIdAsync(string username)
    {
        await using var ctx = db.CreateContext();
        return await ctx.Users.Where(u => u.Username == username).Select(u => u.UserId).SingleAsync();
    }

    /// <summary>Lớp TK-201 (GV gv.minh) ở một ngày xa trong tương lai, đủ buổi cho mọi hoạt động SESSION, mở đăng ký cho phòng ban.</summary>
    private async Task<ClassDetail> TkClassAsync(HttpClient tm, int departmentId)
    {
        var tk = (await tm.GetFromJsonAsync<List<ClassSource>>("/api/classes/sources"))!.Single(s => s.CourseCode == "TK-201");
        var start = Today.AddDays(900 + Random.Shared.Next(0, 600));
        var cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync("/api/classes",
            new CreateClassRequest(tk.CourseVersionId, $"TK9-{Suffix()}", "Lớp kiểm thử S9", start, start.AddDays(5), 10)));
        var minh = await UserIdAsync("gv.minh");
        cls = await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/instructors", new SetClassInstructorsRequest([new(minh, true)])));
        foreach (var a in cls.SessionActivities)
        {
            var from = start.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc) - ClassRules.LocalOffset;
            cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
                new SessionRequest(a.ActivityId, minh, from, from.AddHours(3), "Phòng S9", null, "Mang laptop")));
        }
        await Ok<BatchListItem>(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(null, cls.ClassId, TargetTypes.Department, [departmentId], null, DateTime.UtcNow.AddDays(10))));
        return cls;
    }

    private async Task<int> RegisterAsync(string username, int courseId, int classId)
    {
        var me = await host.LoginAsync(username);
        return (await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(courseId, classId)))).EnrollmentId;
    }

    /// <summary>Dời buổi học về quá khứ (đã diễn ra) để điểm danh được.</summary>
    private async Task MoveSessionAsync(int sessionId, DateTime startUtc)
    {
        await using var ctx = db.CreateContext();
        var s = await ctx.ClassSessions.SingleAsync(x => x.SessionId == sessionId);
        s.StartTime = startUtc;
        s.EndTime = startUtc.AddHours(1);
        await ctx.SaveChangesAsync();
    }

    private async Task CompleteActivityAsync(int enrollmentId, int courseVersionId, int activityId)
    {
        await using var ctx = db.CreateContext();
        ctx.ActivityProgress.Add(new ActivityProgress
        {
            EnrollmentId = enrollmentId, ActivityId = activityId, CourseVersionId = courseVersionId, Status = ProgressStatus.Completed,
            CompletedAt = DateTime.UtcNow, LastAccessAt = DateTime.UtcNow,
        });
        await ctx.SaveChangesAsync();
    }

    private static MultipartFormDataContent FileForm(string name, string body)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(TestFiles.For(name, body));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(file, "file", name);
        return content;
    }

    private static LearnActivity Act(LearnView v, string type) => v.Modules.SelectMany(m => m.Activities).Single(a => a.ActivityType == type);

    private async Task<int> SubmitAndGetIdAsync(string username, int enrollmentId, int activityId, HttpClient gv, int classId)
    {
        var me = await host.LoginAsync(username);
        await Ok<AssignmentOverview>(await me.PostAsync($"/api/learn/{enrollmentId}/activities/{activityId}/submissions", FileForm("bai.pdf", username)));
        return (await gv.GetFromJsonAsync<PagedResult<GradingRow>>($"/api/grading/submissions?classId={classId}&status=SUBMITTED"))!
            .Items.Single(r => r.EnrollmentId == enrollmentId).SubmissionId;
    }

    private static string AttUrl(int classId, int sessionId) => $"/api/classes/{classId}/sessions/{sessionId}/attendance";

    [Fact]
    public async Task S9_demo_attendance_completes_blended_and_manager_finalizes_class()
    {
        var tm = await host.LoginAsync("qldt");
        var (dept, users, userIds) = await NewTeamAsync(3);
        var cls = await TkClassAsync(tm, dept);
        var other = await TkClassAsync(tm, dept);
        var (a, b) = (await RegisterAsync(users[0], cls.CourseId, cls.ClassId), await RegisterAsync(users[1], cls.CourseId, cls.ClassId));
        var c = await RegisterAsync(users[2], other.CourseId, other.ClassId);
        var session = cls.Sessions.Single();
        var learnerA = await host.LoginAsync(users[0]);
        var view = (await learnerA.GetFromJsonAsync<LearnView>($"/api/learn/{a}"))!;
        var (video, assign) = (Act(view, ActivityTypes.Video), Act(view, ActivityTypes.Assignment));
        var gv = await host.LoginAsync("gv.minh");

        // Nhánh 1 + 3: A học video, nộp bài, GV chấm đạt → vẫn Đang học vì buổi học bắt buộc chưa có kết quả tham dự (AT-09)
        await CompleteActivityAsync(a, cls.CourseVersionId, video.ActivityId);
        var subA = await SubmitAndGetIdAsync(users[0], a, assign.ActivityId, gv, cls.ClassId);
        await Ok<GradingRow>(await gv.PutAsJsonAsync($"/api/grading/submissions/{subA}/grade", new GradeRequest(80, null)));

        // FR04-06: lịch của học viên, GV phụ trách; GV khác không thấy; QLĐT xem toàn bộ
        var day = ClassRules.LocalDate(session.StartTime);
        var q = $"/api/schedule?from={day:yyyy-MM-dd}&to={day:yyyy-MM-dd}";
        (await learnerA.GetFromJsonAsync<List<ScheduleEvent>>(q))!.Should().ContainSingle(e => e.SessionId == session.SessionId)
            .Which.Should().Match<ScheduleEvent>(e => e.Role == "LEARNER" && e.EnrollmentId == a && e.Location == "Phòng S9" && e.AttendanceStatus == null);
        (await gv.GetFromJsonAsync<List<ScheduleEvent>>(q))!.Should().Contain(e => e.SessionId == session.SessionId && e.Role == "TEACHER");
        var lan = await host.LoginAsync("gv.lan");
        (await lan.GetFromJsonAsync<List<ScheduleEvent>>(q))!.Should().NotContain(e => e.ClassId == cls.ClassId);
        (await tm.GetFromJsonAsync<List<ScheduleEvent>>(q + "&all=true"))!.Should().Contain(e => e.SessionId == session.SessionId && e.Role == "MANAGER");
        (await gv.GetAsync(q + "&all=true")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await Fails(await learnerA.GetAsync($"/api/schedule?from={day:yyyy-MM-dd}&to={day.AddDays(70):yyyy-MM-dd}"), HttpStatusCode.BadRequest);

        // Chưa tới giờ buổi học → chưa điểm danh được
        var mark = (int enrollment, string status) => new SaveAttendanceRequest([new AttendanceItem(enrollment, status, null)]);
        (await Fails(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId), mark(a, AttendanceStatus.Present)), HttpStatusCode.Conflict))
            .Should().Contain("ATTENDANCE_CLOSED");
        await MoveSessionAsync(session.SessionId, DateTime.UtcNow.AddHours(-2));

        // AT-10: GV ngoài lớp và học viên không xem/ghi được; BR-08: học viên lớp khác bị từ chối, không ghi gì
        (await lan.GetAsync(AttUrl(cls.ClassId, session.SessionId))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await lan.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId), mark(a, AttendanceStatus.Present))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await learnerA.GetAsync(AttUrl(cls.ClassId, session.SessionId))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Fails(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId),
            new SaveAttendanceRequest([new(a, AttendanceStatus.Present, null), new(c, AttendanceStatus.Present, null)])), HttpStatusCode.BadRequest))
            .Should().Contain("NOT_IN_CLASS");
        await Fails(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId), mark(a, "HERE")), HttpStatusCode.BadRequest);
        await using (var ctx = db.CreateContext())
            (await ctx.Attendances.CountAsync(x => x.SessionId == session.SessionId)).Should().Be(0);

        var sheet = (await gv.GetFromJsonAsync<SessionAttendanceView>(AttUrl(cls.ClassId, session.SessionId)))!;
        sheet.Should().Match<SessionAttendanceView>(s => s.CanRecord && s.RequireAttendance && s.Learners.Length == 2);
        sheet.Learners.Select(l => l.EnrollmentId).Should().BeEquivalentTo([a, b]);

        // Nhánh 2: A có mặt, B vắng → A đủ điều kiện, được công nhận hoàn thành ngay; buổi chuyển "Đã diễn ra"
        sheet = await Ok<SessionAttendanceView>(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId),
            new SaveAttendanceRequest([new(a, AttendanceStatus.Present, null), new(b, AttendanceStatus.Absent, "Ốm")])));
        sheet.SessionStatus.Should().Be(SessionStatus.Done);
        sheet.Learners.Single(l => l.EnrollmentId == b).Should().Match<AttendanceLearner>(l => l.Status == AttendanceStatus.Absent && l.Note == "Ốm"
            && l.RecordedByName != null);
        await using (var ctx = db.CreateContext())
        {
            var ea = await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == a);
            ea.Should().Match<Enrollment>(e => e.Status == EnrollmentStatus.Completed && e.Result == EnrollmentResults.Passed
                && e.FinalScore == 80 && e.ProgressPercent == 100);
            (await ctx.Notifications.CountAsync(n => n.UserId == userIds[0] && n.Title.StartsWith("Bạn đã hoàn thành"))).Should().Be(1);
            (await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == b)).Status.Should().Be(EnrollmentStatus.NotStarted);
        }
        view = (await learnerA.GetFromJsonAsync<LearnView>($"/api/learn/{a}"))!;
        Act(view, ActivityTypes.Session).Should().Match<LearnActivity>(x => x.Progress.Status == ProgressStatus.Completed
            && x.Sessions.Single().AttendanceStatus == AttendanceStatus.Present);
        (await learnerA.GetFromJsonAsync<List<ScheduleEvent>>(
            $"/api/schedule?from={Today.AddDays(-1):yyyy-MM-dd}&to={Today:yyyy-MM-dd}"))!
            .Should().Contain(e => e.SessionId == session.SessionId && e.AttendanceStatus == AttendanceStatus.Present);

        // Sửa điểm danh: B có mặt rồi lại vắng → hoạt động buổi học của B quay về Đang học; A sửa thành vắng vẫn giữ Hoàn thành
        await Ok<SessionAttendanceView>(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId), mark(b, AttendanceStatus.Present)));
        await using (var ctx = db.CreateContext())
        {
            (await ctx.ActivityProgress.SingleAsync(p => p.EnrollmentId == b && p.ActivityId == session.ActivityId)).Status.Should().Be(ProgressStatus.Completed);
            (await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == b)).Status.Should().Be(EnrollmentStatus.InProgress);
        }
        await Ok<SessionAttendanceView>(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId),
            new SaveAttendanceRequest([new(a, AttendanceStatus.Absent, null), new(b, AttendanceStatus.Absent, null)])));
        await using (var ctx = db.CreateContext())
        {
            (await ctx.ActivityProgress.SingleAsync(p => p.EnrollmentId == b && p.ActivityId == session.ActivityId)).Status.Should().Be(ProgressStatus.InProgress);
            (await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == a)).Status.Should().Be(EnrollmentStatus.Completed);
            var log = await ctx.AuditLogs.Where(l => l.Action == "ATTENDANCE_UPDATE" && l.EntityId == cls.ClassId).OrderByDescending(l => l.AuditLogId).FirstAsync();
            log.DataJson.Should().Contain("\"oldStatus\":\"PRESENT\"").And.Contain("\"newStatus\":\"ABSENT\"");
        }

        // Vắng có phép phải kèm lý do; "Đi muộn" không còn là trạng thái
        SaveAttendanceRequest Excuse(string? why) => new([new(b, AttendanceStatus.Excused, why)]);
        (await Fails(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId), Excuse("  ")), HttpStatusCode.BadRequest))
            .Should().Contain("lý do");
        (await Fails(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId), mark(b, "LATE")), HttpStatusCode.BadRequest)).Should().NotBeEmpty();
        sheet = await Ok<SessionAttendanceView>(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId), Excuse("Nghỉ ốm")));
        sheet.Learners.Single(l => l.EnrollmentId == b).Should().Match<AttendanceLearner>(l => l.Status == AttendanceStatus.Excused && l.Note == "Nghỉ ốm");
        await using (var ctx = db.CreateContext())
            (await ctx.ActivityProgress.SingleAsync(p => p.EnrollmentId == b && p.ActivityId == session.ActivityId)).Status.Should().Be(ProgressStatus.InProgress);
        await Ok<SessionAttendanceView>(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId), mark(b, AttendanceStatus.Absent)));

        // FR04-16: GV lớp theo dõi ma trận; B còn thiếu buổi học (vắng), video, bài tập (chờ chấm sau khi nộp)
        var subB = await SubmitAndGetIdAsync(users[1], b, assign.ActivityId, gv, cls.ClassId);
        var track = (await gv.GetFromJsonAsync<ClassTracking>($"/api/classes/{cls.ClassId}/tracking"))!;
        track.Learners.Should().HaveCount(2);
        track.Learners.Single(l => l.EnrollmentId == a).Missing.Should().BeEmpty();
        var rowB = track.Learners.Single(l => l.EnrollmentId == b);
        rowB.Missing.Should().Contain(m => m.Contains("(vắng)")).And.Contain(m => m.Contains("(chờ chấm)")).And.Contain(video.Title);
        rowB.Cells.Single(x => x.ActivityId == assign.ActivityId).Pending.Should().BeTrue();
        rowB.Cells.Single(x => x.ActivityId == session.ActivityId).Detail.Should().Be("Vắng");
        track.CanFinalize.Should().BeFalse();
        (await lan.GetAsync($"/api/classes/{cls.ClassId}/tracking")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // FR04-19: chỉ QLĐT; lớp phải kết thúc; còn bài chờ chấm thì chặn
        (await gv.PostAsync($"/api/classes/{cls.ClassId}/finalize", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Fails(await tm.PostAsync($"/api/classes/{cls.ClassId}/finalize", null), HttpStatusCode.Conflict)).Should().Contain("CLASS_NOT_COMPLETED");
        await using (var ctx = db.CreateContext())
            await ctx.Classes.Where(x => x.ClassId == cls.ClassId).ExecuteUpdateAsync(u => u.SetProperty(x => x.Status, ClassStatus.InProgress));
        await Ok<ClassDetail>(await tm.PostAsync($"/api/classes/{cls.ClassId}/complete", null));
        track = (await tm.GetFromJsonAsync<ClassTracking>($"/api/classes/{cls.ClassId}/tracking"))!;
        track.Should().Match<ClassTracking>(t => !t.CanFinalize && t.WillFailCount == 1 && t.FinalizeIssues.Single().Contains("1 bài nộp"));
        (await Fails(await tm.PostAsync($"/api/classes/{cls.ClassId}/finalize", null), HttpStatusCode.UnprocessableEntity)).Should().Contain("FINALIZE_BLOCKED");

        await Ok<GradingRow>(await gv.PutAsJsonAsync($"/api/grading/submissions/{subB}/grade", new GradeRequest(50, "Chưa đạt")));
        track = await Ok<ClassTracking>(await tm.PostAsync($"/api/classes/{cls.ClassId}/finalize", null));
        track.Should().Match<ClassTracking>(t => t.Finalized && t.FinalizedByName != null && !t.CanFinalize && t.WillFailCount == 0);
        var tmId = await UserIdAsync("qldt");
        await using (var ctx = db.CreateContext())
        {
            var ea = await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == a);
            ea.Should().Match<Enrollment>(e => e.Status == EnrollmentStatus.Completed && e.FinalizedBy == tmId && e.FinalizedAt != null);
            var eb = await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == b);
            eb.Should().Match<Enrollment>(e => e.Status == EnrollmentStatus.Closed && e.Result == EnrollmentResults.Failed
                && e.FinalizedBy == tmId && e.FinalScore == 50);
            var note = await ctx.Notifications.SingleAsync(n => n.UserId == userIds[1] && n.Title.Contains("chưa đạt"));
            note.Content.Should().Contain("Còn thiếu");
            (await ctx.AuditLogs.CountAsync(l => l.Action == "CLASS_FINALIZE" && l.EntityId == cls.ClassId)).Should().Be(1);
            // Lớp khác không bị ảnh hưởng
            (await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == c)).Status.Should().Be(EnrollmentStatus.NotStarted);
        }
        (await Fails(await tm.PostAsync($"/api/classes/{cls.ClassId}/finalize", null), HttpStatusCode.Conflict)).Should().Contain("CLASS_FINALIZED");
        (await Fails(await gv.PutAsJsonAsync(AttUrl(cls.ClassId, session.SessionId), mark(b, AttendanceStatus.Present)), HttpStatusCode.Conflict))
            .Should().Contain("ATTENDANCE_CLOSED");
        // Ghi danh đã chốt chỉ xem lại
        var learnerB = await host.LoginAsync(users[1]);
        (await Fails(await learnerB.PostAsync($"/api/learn/{b}/activities/{video.ActivityId}/heartbeat",
            JsonContent.Create(new HeartbeatRequest(0, 5, 5))), HttpStatusCode.Conflict)).Should().Contain("ENROLLMENT_CLOSED");
    }

    [Fact]
    public async Task Path_progress_counts_shared_sql_enrollment_for_both_programs()
    {
        var tm = await host.LoginAsync("qldt");
        var courses = (await tm.GetFromJsonAsync<PagedResult<CourseListItem>>("/api/courses?pageSize=200"))!.Items.ToDictionary(c => c.Code);
        var (sql, erp) = (courses["SQL-101"].CourseId, courses["ERP-101"].CourseId);
        var (_, _, ids) = await NewTeamAsync(1);
        var x = ids[0];

        async Task<PathDetail> NewPath(params PathCourseItem[] items)
        {
            var p = await Ok<PathDetail>(await tm.PostAsJsonAsync("/api/learning-paths", new CreatePathRequest($"P9-{Suffix()}", "Chương trình S9", null, 30)));
            await Ok<PathDetail>(await tm.PutAsJsonAsync($"/api/learning-paths/{p.LearningPathId}/courses", new SetPathCoursesRequest(items)));
            return await Ok<PathDetail>(await tm.PostAsync($"/api/learning-paths/{p.LearningPathId}/activate", null));
        }
        var pathA = await NewPath(new PathCourseItem(sql), new PathCourseItem(erp, IsRequired: false));
        var pathB = await NewPath(new PathCourseItem(sql));
        await Ok<AssignResult>(await tm.PostAsJsonAsync("/api/assignments", new AssignRequest(null, null, pathA.LearningPathId, TargetTypes.User, [x], null, null)));
        await Ok<AssignResult>(await tm.PostAsJsonAsync("/api/assignments", new AssignRequest(null, null, pathB.LearningPathId, TargetTypes.User, [x], null, null)));

        var progA = (await tm.GetFromJsonAsync<PathProgressView>($"/api/learning-paths/{pathA.LearningPathId}/progress"))!;
        progA.Should().Match<PathProgressView>(p => p.RequiredCount == 1 && p.LearnerCount == 1 && p.CompletedCount == 0);
        var cellA = progA.Learners.Single().Courses.Single(c => c.CourseId == sql);
        cellA.Should().Match<PathProgressCell>(c => !c.IsPassed && c.CurrentEnrollmentId != null && c.CurrentStatus == EnrollmentStatus.NotStarted);

        // Một ghi danh SQL duy nhất (BR-15); hoàn thành nó → cả hai chương trình đạt (AT-15)
        await using (var ctx = db.CreateContext())
        {
            var e = await ctx.Enrollments.SingleAsync(e => e.UserId == x && e.CourseId == sql);
            e.EnrollmentId.Should().Be(cellA.CurrentEnrollmentId!.Value);
            e.Status = EnrollmentStatus.Completed;
            e.Result = EnrollmentResults.Passed;
            e.StartedAt = e.CompletedAt = DateTime.UtcNow;
            e.ProgressPercent = 100;
            await ctx.SaveChangesAsync();
        }
        progA = (await tm.GetFromJsonAsync<PathProgressView>($"/api/learning-paths/{pathA.LearningPathId}/progress"))!;
        var progB = (await tm.GetFromJsonAsync<PathProgressView>($"/api/learning-paths/{pathB.LearningPathId}/progress"))!;
        progA.Learners.Single().Should().Match<PathProgressLearner>(l => l.IsCompleted && l.Percent == 100 && l.PassedRequired == 1);
        progA.Learners.Single().Courses.Single(c => c.CourseId == sql).IsRecognizedFromOther.Should().BeFalse(); // A tạo ghi danh
        progA.Learners.Single().Courses.Single(c => c.CourseId == erp).IsPassed.Should().BeFalse();             // tự chọn, không tính
        progB.Learners.Single().Should().Match<PathProgressLearner>(l => l.IsCompleted && l.Percent == 100);
        progB.Learners.Single().Courses.Single().IsRecognizedFromOther.Should().BeTrue();                       // B dùng chung
        progB.CompletedCount.Should().Be(1);

        var gv = await host.LoginAsync("gv.minh");
        (await gv.GetAsync($"/api/learning-paths/{pathA.LearningPathId}/progress")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Reminders_are_sent_once_for_due_courses_and_next_day_sessions()
    {
        var tm = await host.LoginAsync("qldt");
        var (dept, users, ids) = await NewTeamAsync(1);
        var cls = await TkClassAsync(tm, dept);
        var e = await RegisterAsync(users[0], cls.CourseId, cls.ClassId);
        var session = cls.Sessions.Single();
        var now = DateTime.UtcNow;
        await MoveSessionAsync(session.SessionId, now.AddHours(5));
        var minh = await UserIdAsync("gv.minh");
        await using (var ctx = db.CreateContext())
        {
            var row = await ctx.Enrollments.SingleAsync(x => x.EnrollmentId == e);
            row.DueDate = ClassRules.Today(now).AddDays(2);
            await ctx.SaveChangesAsync();

            await Reminders.RunAsync(ctx, now, default);
            await Reminders.RunAsync(ctx, now.AddHours(1), default); // chạy lại không gửi trùng

            (await ctx.Notifications.CountAsync(n => n.UserId == ids[0] && n.Type == NotificationTypes.DueReminder
                                                     && n.RefType == NotificationRefs.Enrollment && n.RefId == e)).Should().Be(1);
            (await ctx.Notifications.CountAsync(n => n.Type == NotificationTypes.DueReminder && n.RefType == NotificationRefs.Session
                                                     && n.RefId == session.SessionId)).Should().Be(2); // học viên + GV buổi
            (await ctx.Notifications.SingleAsync(n => n.UserId == minh && n.RefType == NotificationRefs.Session && n.RefId == session.SessionId))
                .Title.Should().StartWith($"Nhắc lịch: lớp {cls.Code}");
        }
        // Thông báo nhắc buổi học mở trang lịch
        var me = await host.LoginAsync(users[0]);
        var list = (await me.GetFromJsonAsync<BravoLms.Api.Features.Platform.NotificationPage>("/api/notifications"))!;
        list.Items.Should().Contain(n => n.Type == NotificationTypes.DueReminder && n.Link == "/schedule");
    }
}
