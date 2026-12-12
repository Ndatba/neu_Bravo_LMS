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
/// Kiểm thử tích hợp Sprint 6 (AD02): giao học với T1–T4 (FR03-02, FR03-09, BR-15, BR-16), sức chứa lớp (FR03-08),
/// mở tự đăng ký (FR03-05), danh sách ghi danh, rút/hủy, hủy đợt (FR03-10).
/// Không để lại ghi danh đang hiệu lực của nv.chi/gv.lan cho khóa TK-201 (test Sprint 5 dùng tới).
/// </summary>
[Collection("db")]
public class AssignmentTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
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

    private async Task<int> UserIdAsync(string username)
    {
        await using var ctx = db.CreateContext();
        return await ctx.Users.Where(u => u.Username == username).Select(u => u.UserId).SingleAsync();
    }

    private async Task<int> DepartmentIdAsync(string code)
    {
        await using var ctx = db.CreateContext();
        return await ctx.Departments.Where(d => d.Code == code).Select(d => d.DepartmentId).SingleAsync();
    }

    private static async Task<Dictionary<string, CourseListItem>> CoursesAsync(HttpClient tm) =>
        (await tm.GetFromJsonAsync<PagedResult<CourseListItem>>("/api/courses?pageSize=200"))!.Items.ToDictionary(c => c.Code);

    private static async Task<PathDetail> ActivePathAsync(HttpClient tm, params PathCourseItem[] courses)
    {
        var path = await Ok<PathDetail>(await tm.PostAsJsonAsync("/api/learning-paths",
            new CreatePathRequest($"P6-{Suffix()}", "Chương trình kiểm thử S6", null, 30)));
        await Ok<PathDetail>(await tm.PutAsJsonAsync($"/api/learning-paths/{path.LearningPathId}/courses", new SetPathCoursesRequest(courses)));
        return await Ok<PathDetail>(await tm.PostAsync($"/api/learning-paths/{path.LearningPathId}/activate", null));
    }

    /// <summary>Lớp TK-201 đã lập lịch (một buổi cho mỗi hoạt động SESSION) với sức chứa cho trước.</summary>
    private async Task<ClassDetail> ScheduledTkClassAsync(HttpClient tm, int? capacity)
    {
        var tk = (await tm.GetFromJsonAsync<List<ClassSource>>("/api/classes/sources"))!.Single(s => s.CourseCode == "TK-201");
        var start = Today.AddDays(150 + Random.Shared.Next(0, 300));
        var cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync("/api/classes",
            new CreateClassRequest(tk.CourseVersionId, $"TK6-{Suffix()}", "Lớp kiểm thử S6", start, start.AddDays(5), capacity)));
        var minh = await UserIdAsync("gv.minh");
        cls = await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/instructors",
            new SetClassInstructorsRequest([new(minh, true)])));
        var day = 0;
        foreach (var a in cls.SessionActivities)
        {
            var d = start.AddDays(day++);
            var from = d.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc) - ClassRules.LocalOffset;
            cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
                new SessionRequest(a.ActivityId, minh, from, from.AddHours(1), "Phòng S6", null, null)));
        }
        cls.Status.Should().Be(ClassStatus.Scheduled);
        return cls;
    }

    private static Task<HttpResponseMessage> Preview(HttpClient tm, AssignRequest req) => tm.PostAsJsonAsync("/api/assignments/preview", req);

    [Fact]
    public async Task S6_demo_assign_path_to_department_recognizes_and_shares_sql()
    {
        var tm = await host.LoginAsync("qldt");
        var courses = await CoursesAsync(tm);
        var (erp, sql) = (courses["ERP-101"].CourseId, courses["SQL-101"].CourseId);
        var (an, binh, minh) = (await UserIdAsync("nv.an"), await UserIdAsync("nv.binh"), await UserIdAsync("gv.minh"));
        var ptk = await DepartmentIdAsync("PTK");

        // Chương trình B "nâng cao" cũng chứa SQL-101 như chương trình ONB-TK trong dữ liệu mẫu
        var pathB = await ActivePathAsync(tm, new PathCourseItem(sql), new PathCourseItem(erp, IsRequired: false));
        var req = new AssignRequest(null, null, pathB.LearningPathId, TargetTypes.Department, [ptk], null, null);
        var preview = await Ok<AssignPreview>(await Preview(tm, req));
        preview.Issues.Should().BeEmpty();
        preview.DueDate.Should().Be(Today.AddDays(30)); // mặc định theo thời lượng chương trình
        preview.TargetLabel.Should().Be("Phòng Triển khai");

        PlanItemDto Item(int user, int course) => preview.Users.Single(u => u.UserId == user).Items.Single(i => i.CourseId == course);
        Item(an, sql).Situation.Should().Be(AssignSituation.Recognized);   // T3: đã tự học và Đạt
        Item(binh, sql).Situation.Should().Be(AssignSituation.Shared);     // T2: đang học từ ONB-TK
        Item(minh, sql).Situation.Should().Be(AssignSituation.New);        // T1
        Item(an, erp).Situation.Should().Be(AssignSituation.Shared);
        preview.Warnings.Should().Contain(w => w.Contains("hạn muộn hơn")); // hạn ONB-TK (45 ngày) muộn hơn hạn B (30 ngày)

        await using (var ctx = db.CreateContext())
        {
            var before = await ctx.Enrollments.CountAsync(e => e.UserId == binh && e.CourseId == sql);
            var result = await Ok<AssignResult>(await tm.PostAsJsonAsync("/api/assignments", req));
            result.AssignmentCount.Should().Be(preview.Users.Length);
            result.RecognizedCount.Should().BeGreaterThanOrEqualTo(1);
            result.SharedCount.Should().BeGreaterThanOrEqualTo(2);

            // Mỗi nhân viên một dòng giao (TargetType USER), chung BatchId
            var rows = await ctx.TrainingAssignments.Where(t => t.BatchId == result.BatchId).ToListAsync();
            rows.Should().OnlyContain(t => t.Mode == AssignmentModes.Assign && t.TargetType == TargetTypes.User
                                           && t.LearningPathId == pathB.LearningPathId && t.DueDate == Today.AddDays(30));
            rows.Select(t => t.TargetId).Should().Contain([an, binh, minh]);

            // BR-15: không tạo ghi danh SQL thứ hai cho nv.binh; nv.an không có ghi danh mới
            (await ctx.Enrollments.CountAsync(e => e.UserId == binh && e.CourseId == sql)).Should().Be(before);
            (await ctx.Enrollments.CountAsync(e => e.UserId == an && rows.Select(r => (int?)r.TrainingAssignmentId).Contains(e.TrainingAssignmentId))).Should().Be(0);
            var minhRow = rows.Single(r => r.TargetId == minh);
            var minhSql = await ctx.Enrollments.SingleAsync(e => e.UserId == minh && e.CourseId == sql && e.Status == EnrollmentStatus.NotStarted);
            minhSql.TrainingAssignmentId.Should().Be(minhRow.TrainingAssignmentId);
            minhSql.Source.Should().Be(EnrollmentSources.Assigned);
            minhSql.DueDate.Should().Be(Today.AddDays(30));
        }

        // Chương trình C cũng chứa SQL → gv.minh dùng chung ghi danh do B tạo (giao A rồi B không trùng)
        var pathC = await ActivePathAsync(tm, new PathCourseItem(sql));
        var previewC = await Ok<AssignPreview>(await Preview(tm,
            new AssignRequest(null, null, pathC.LearningPathId, TargetTypes.User, [minh], Today.AddDays(10), null)));
        previewC.Users.Single().Items.Single().Situation.Should().Be(AssignSituation.Shared);
        await Ok<AssignResult>(await tm.PostAsJsonAsync("/api/assignments",
            new AssignRequest(null, null, pathC.LearningPathId, TargetTypes.User, [minh], Today.AddDays(10), null)));
        await using (var ctx = db.CreateContext())
            (await ctx.Enrollments.CountAsync(e => e.UserId == minh && e.CourseId == sql && EnrollmentStatus.Active.Contains(e.Status))).Should().Be(1);

        // Giao lại B cho cùng phòng → mọi người đã được giao, bỏ qua
        var again = await Ok<AssignPreview>(await Preview(tm, req));
        again.Users.Should().OnlyContain(u => u.SkipReason != null);
        (await Fails(await tm.PostAsJsonAsync("/api/assignments", req), HttpStatusCode.BadRequest)).Should().Contain("ASSIGN_EMPTY");

        // Người được giao nhận thông báo; danh sách đợt và chi tiết đợt
        var minhClient = await host.LoginAsync("gv.minh");
        var notes = await minhClient.GetFromJsonAsync<NotificationPage>("/api/notifications?pageSize=50");
        notes!.Items.Should().Contain(n => n.Type == NotificationTypes.Assignment && n.Title.Contains(pathB.Code) && n.Link == "/my/tasks");
        var batches = await tm.GetFromJsonAsync<PagedResult<BatchListItem>>($"/api/assignments?q={pathB.Code}");
        var batch = batches!.Items.Should().ContainSingle().Subject;
        batch.ContentType.Should().Be("PATH");
        batch.Mode.Should().Be(AssignmentModes.Assign);
        var detail = await tm.GetFromJsonAsync<BatchDetail>($"/api/assignments/batches/{batch.BatchId}");
        detail!.Rows.Single(r => r.TargetId == minh).Enrollments.Should().ContainSingle(e => e.CourseCode == "SQL-101");

        // Danh sách ghi danh lọc theo khóa + nguồn hiển thị chương trình
        var list = await tm.GetFromJsonAsync<PagedResult<EnrollmentListItem>>($"/api/enrollments?courseId={sql}&status=ACTIVE&pageSize=100");
        list!.Items.Should().Contain(e => e.UserId == minh && e.SourceLabel == $"Chương trình {pathB.Code}");
        list.Items.Should().OnlyContain(e => e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress);
    }

    [Fact]
    public async Task Blended_assignment_needs_open_class_and_respects_capacity()
    {
        var tm = await host.LoginAsync("qldt");
        var courses = await CoursesAsync(tm);
        var tk = courses["TK-201"].CourseId;
        var (lan, chi) = (await UserIdAsync("gv.lan"), await UserIdAsync("nv.chi"));

        // Khóa Blended không giao thẳng; chương trình có khóa Blended bắt buộc phải chọn lớp
        (await Fails(await Preview(tm, new AssignRequest(tk, null, null, TargetTypes.User, [lan], null, null)), HttpStatusCode.BadRequest))
            .Should().Contain("NOT_SELF_PACED");
        var path = await ActivePathAsync(tm, new PathCourseItem(tk));
        var noClass = await Ok<AssignPreview>(await Preview(tm, new AssignRequest(null, null, path.LearningPathId, TargetTypes.User, [lan], null, null)));
        noClass.Issues.Should().Contain(i => i.Contains("Chọn lớp cho khóa đào tạo kết hợp TK-201"));

        // Lớp Nháp chưa nhận học viên
        var tkSource = (await tm.GetFromJsonAsync<List<ClassSource>>("/api/classes/sources"))!.Single(s => s.CourseCode == "TK-201");
        var draft = await Ok<ClassDetail>(await tm.PostAsJsonAsync("/api/classes",
            new CreateClassRequest(tkSource.CourseVersionId, $"TKD-{Suffix()}", "Lớp nháp", Today.AddDays(40), Today.AddDays(45), 5)));
        (await Fails(await Preview(tm, new AssignRequest(null, draft.ClassId, null, TargetTypes.User, [lan], null, null)), HttpStatusCode.BadRequest))
            .Should().Contain("CLASS_NOT_OPEN");

        // Sức chứa 1: giao 2 người → chặn; giao 1 người → giữ chỗ; hạn mặc định = ngày kết thúc lớp
        var cls = await ScheduledTkClassAsync(tm, capacity: 1);
        var two = new AssignRequest(null, cls.ClassId, null, TargetTypes.User, [lan, chi], null, null);
        var full = await Ok<AssignPreview>(await Preview(tm, two));
        full.Issues.Should().Contain(i => i.Contains("còn 1 chỗ, cần 2"));
        (await Fails(await tm.PostAsJsonAsync("/api/assignments", two), HttpStatusCode.UnprocessableEntity)).Should().Contain("ASSIGN_INVALID");

        var one = new AssignRequest(null, cls.ClassId, null, TargetTypes.User, [lan], null, null);
        var first = await Ok<AssignResult>(await tm.PostAsJsonAsync("/api/assignments", one));
        first.EnrollmentCount.Should().Be(1);
        await using (var ctx = db.CreateContext())
        {
            (await ctx.Classes.Where(c => c.ClassId == cls.ClassId).Select(c => c.EnrolledCount).SingleAsync()).Should().Be(1);
            var e = await ctx.Enrollments.SingleAsync(x => x.UserId == lan && x.ClassId == cls.ClassId);
            e.DueDate.Should().Be(cls.EndDate);
        }
        (await Ok<AssignPreview>(await Preview(tm, new AssignRequest(null, cls.ClassId, null, TargetTypes.User, [chi], null, null))))
            .Issues.Should().Contain(i => i.Contains("còn 0 chỗ"));

        // Danh sách học viên của lớp: QLĐT xem được; GV lớp xem được; GV khác bị chặn; thiếu classId bị chặn
        var list = await tm.GetFromJsonAsync<PagedResult<EnrollmentListItem>>($"/api/enrollments?classId={cls.ClassId}");
        var enrollment = list!.Items.Should().ContainSingle().Subject;
        enrollment.SourceLabel.Should().Be("Giao lớp");
        var minhClient = await host.LoginAsync("gv.minh");
        (await minhClient.GetAsync($"/api/enrollments?classId={cls.ClassId}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await minhClient.GetAsync("/api/enrollments")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var lanClient = await host.LoginAsync("gv.lan");
        (await lanClient.GetAsync($"/api/enrollments?classId={cls.ClassId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Đổi hạn, rút học (lý do vào nhật ký, trả chỗ) → giao lại là T4 học lại
        await Fails(await tm.PutAsJsonAsync($"/api/enrollments/{enrollment.EnrollmentId}/due-date", new DueDateRequest(Today.AddDays(-1))), HttpStatusCode.BadRequest);
        (await tm.PutAsJsonAsync($"/api/enrollments/{enrollment.EnrollmentId}/due-date", new DueDateRequest(cls.EndDate.AddDays(7)))).StatusCode
            .Should().Be(HttpStatusCode.NoContent);
        (await tm.PostAsJsonAsync($"/api/enrollments/{enrollment.EnrollmentId}/cancel",
            new CancelEnrollmentRequest(EnrollmentStatus.Withdrawn, "Nhân viên chuyển dự án"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        await Fails(await tm.PostAsJsonAsync($"/api/enrollments/{enrollment.EnrollmentId}/cancel",
            new CancelEnrollmentRequest(EnrollmentStatus.Cancelled, "Lần nữa")), HttpStatusCode.Conflict);
        await using (var ctx = db.CreateContext())
        {
            (await ctx.Classes.Where(c => c.ClassId == cls.ClassId).Select(c => c.EnrolledCount).SingleAsync()).Should().Be(0);
            (await ctx.AuditLogs.AnyAsync(l => l.Action == "ENROLLMENT_WITHDRAW" && l.EntityId == enrollment.EnrollmentId && l.Note == "Nhân viên chuyển dự án"))
                .Should().BeTrue();
            (await ctx.AuditLogs.AnyAsync(l => l.Action == "ENROLLMENT_DUE" && l.EntityId == enrollment.EnrollmentId)).Should().BeTrue();
        }
        var retake = await Ok<AssignPreview>(await Preview(tm, one));
        retake.Users.Single().Items.Single().Situation.Should().Be(AssignSituation.Retake);
        var second = await Ok<AssignResult>(await tm.PostAsJsonAsync("/api/assignments", one));

        // Hủy đợt: ghi danh chưa bắt đầu do đợt tạo bị hủy, trả chỗ lớp
        (await tm.PostAsJsonAsync($"/api/assignments/batches/{second.BatchId}/cancel", new CancelBatchRequest("Giao nhầm lớp")))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        await Fails(await tm.PostAsJsonAsync($"/api/assignments/batches/{second.BatchId}/cancel", new CancelBatchRequest("x")), HttpStatusCode.Conflict);
        await using (var ctx = db.CreateContext())
        {
            (await ctx.Classes.Where(c => c.ClassId == cls.ClassId).Select(c => c.EnrolledCount).SingleAsync()).Should().Be(0);
            (await ctx.Enrollments.CountAsync(e => e.UserId == lan && e.ClassId == cls.ClassId && EnrollmentStatus.Active.Contains(e.Status))).Should().Be(0);
            (await ctx.TrainingAssignments.Where(t => t.BatchId == second.BatchId).Select(t => t.Status).SingleAsync()).Should().Be(AssignmentStatus.Cancelled);
        }
    }

    [Fact]
    public async Task Open_registration_for_self_paced_course_and_class()
    {
        var tm = await host.LoginAsync("qldt");
        var courses = await CoursesAsync(tm);
        var (plt, ptk) = (await DepartmentIdAsync("PLT"), await DepartmentIdAsync("PTK"));
        var until = DateTime.UtcNow.AddDays(14);

        await Fails(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(courses["TK-201"].CourseId, null, TargetTypes.All_, null, null, until)), HttpStatusCode.BadRequest);
        await Fails(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(courses["ERP-101"].CourseId, null, TargetTypes.User, [1], null, until)), HttpStatusCode.BadRequest);
        await Fails(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(courses["ERP-101"].CourseId, null, TargetTypes.All_, null, null, DateTime.UtcNow.AddDays(-1))), HttpStatusCode.BadRequest);

        var opened = await Ok<BatchListItem>(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(courses["ERP-101"].CourseId, null, TargetTypes.Department, [plt, ptk], null, until)));
        opened.Mode.Should().Be(AssignmentModes.Open);
        opened.ContentType.Should().Be("COURSE");
        opened.ContentCode.Should().Be("ERP-101");
        opened.RowCount.Should().Be(2);
        opened.IsOpenNow.Should().BeTrue();
        await using (var ctx = db.CreateContext())
        {
            var rows = await ctx.TrainingAssignments.Where(t => t.BatchId == opened.BatchId).ToListAsync();
            rows.Select(r => r.TargetId).Should().BeEquivalentTo(new int?[] { plt, ptk });
            rows.Should().OnlyContain(r => r.TargetType == TargetTypes.Department && r.DueDate == null && r.OpenUntil != null);
            // Mở đăng ký không tạo ghi danh nào (AD02-A4)
            (await ctx.Enrollments.CountAsync(e => rows.Select(r => (int?)r.TrainingAssignmentId).Contains(e.TrainingAssignmentId))).Should().Be(0);
        }

        // Mở lớp cho toàn công ty, chưa đặt ngày đóng
        var cls = await ScheduledTkClassAsync(tm, capacity: null);
        var openClass = await Ok<BatchListItem>(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(null, cls.ClassId, TargetTypes.All_, null, null, null)));
        openClass.ContentType.Should().Be("CLASS");
        openClass.TargetLabel.Should().Be("Toàn công ty");

        // Đóng đăng ký = hủy đợt
        (await tm.PostAsJsonAsync($"/api/assignments/batches/{opened.BatchId}/cancel", new CancelBatchRequest("Hết đợt"))).StatusCode
            .Should().Be(HttpStatusCode.NoContent);
        var list = await tm.GetFromJsonAsync<PagedResult<BatchListItem>>("/api/assignments?mode=OPEN&pageSize=100");
        list!.Items.Single(b => b.BatchId == opened.BatchId).Should().Match<BatchListItem>(b => b.ActiveCount == 0 && !b.IsOpenNow);
        list.Items.Should().OnlyContain(b => b.Mode == AssignmentModes.Open);

        // Chỉ QLĐT được giao/mở
        var emp = await host.LoginAsync("nv.an");
        (await emp.GetAsync("/api/assignments")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
