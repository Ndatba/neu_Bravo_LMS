using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Data.Seed;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Learning;
using BravoLms.Api.Features.Reports;
using BravoLms.Api.Features.Training;
using ClosedXML.Excel;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Tests;

/// <summary>
/// Kiểm thử tích hợp Sprint 11 (F06): so số liệu báo cáo với bộ dữ liệu có giá trị kỳ vọng (NFR-D05, AT-13), phạm vi GV (FR06-04),
/// hồ sơ đào tạo (FR06-05), tệp XLSX (FR06-06) và gom nhóm trên máy chủ với mẫu vài trăm ghi danh.
/// Mỗi test tự tạo phòng ban riêng và lọc theo phòng ban đó nên không phụ thuộc dữ liệu của test khác.
/// </summary>
[Collection("db")]
public class ReportTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
    private static DateOnly Today => ClassRules.Today(DateTime.UtcNow);
    private static string? _hash;

    private static async Task<T> Ok<T>(HttpResponseMessage res)
    {
        res.IsSuccessStatusCode.Should().BeTrue(await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    /// <summary>VN 08:00 của một ngày → UTC.</summary>
    private static DateTime At(int y, int m, int d) => new DateTime(y, m, d, 8, 0, 0, DateTimeKind.Utc) - ClassRules.LocalOffset;

    private async Task<Department> NewDepartmentAsync(int? parentId = null)
    {
        await using var ctx = db.CreateContext();
        var code = $"R{Suffix()}";
        var d = new Department { Code = code, Name = $"Phòng báo cáo {code}", ParentId = parentId };
        ctx.Departments.Add(d);
        await ctx.SaveChangesAsync();
        return d;
    }

    private async Task<User[]> NewUsersAsync(int departmentId, int count)
    {
        await using var ctx = db.CreateContext();
        var code = $"U{Suffix()}";
        _hash ??= new PasswordHasher<User>().HashPassword(new User(), DevSeeder.DemoPassword);
        var users = Enumerable.Range(1, count).Select(i => new User
        {
            EmployeeCode = $"{code}{i:00}", Username = $"{code.ToLowerInvariant()}.{i:00}", FullName = $"Học viên {code} {i:00}",
            Email = $"{code.ToLowerInvariant()}.{i:00}@bravo.test", DepartmentId = departmentId, PasswordHash = _hash,
            PasswordChangedAt = DateTime.UtcNow.AddDays(-1), CreatedAt = DateTime.UtcNow,
            Roles = [new UserRole { RoleCode = RoleCodes.Employee, GrantedAt = DateTime.UtcNow }],
        }).ToArray();
        ctx.Users.AddRange(users);
        await ctx.SaveChangesAsync();
        return users;
    }

    private async Task<(int CourseId, int VersionId)> PublishedAsync(string code)
    {
        await using var ctx = db.CreateContext();
        return await ctx.CourseVersions.Where(v => v.Course!.Code == code && v.Status == VersionStatus.Published)
            .Select(v => new ValueTuple<int, int>(v.CourseId, v.CourseVersionId)).SingleAsync();
    }

    private async Task<int> UserIdAsync(string username)
    {
        await using var ctx = db.CreateContext();
        return await ctx.Users.Where(u => u.Username == username).Select(u => u.UserId).SingleAsync();
    }

    private static Enrollment E(User u, (int CourseId, int VersionId) c, DateTime enrolled, string status, DateOnly? due,
        decimal? score = null, DateTime? completed = null, int? finalizedBy = null) => new()
    {
        UserId = u.UserId, CourseId = c.CourseId, CourseVersionId = c.VersionId, Source = EnrollmentSources.Self, EnrolledAt = enrolled,
        Status = status, DueDate = due, CreatedAt = enrolled,
        ProgressPercent = status == EnrollmentStatus.Completed ? 100 : status == EnrollmentStatus.InProgress ? 40 : 0,
        Result = status == EnrollmentStatus.Completed ? EnrollmentResults.Passed : status == EnrollmentStatus.Closed ? EnrollmentResults.Failed : null,
        FinalScore = score, CompletedAt = completed,
        StartedAt = status is EnrollmentStatus.NotStarted ? null : enrolled.AddHours(1),
        FinalizedBy = status == EnrollmentStatus.Closed ? finalizedBy : null, FinalizedAt = status == EnrollmentStatus.Closed ? enrolled.AddDays(20) : null,
    };

    private const string Nov = "from=2026-11-01&to=2026-11-30";

    /// <summary>
    /// Bộ dữ liệu kỳ vọng (AT-13): phòng D (a1, a2, a3) có phòng con D2 (b1, b2); phòng E (c1) nằm ngoài. Kỳ 01–30/11/2026.
    /// <code>
    /// #1 a1 SQL  Hoàn thành 90   (hạn 30/11)          #6 b1 SQL Hoàn thành 70 (không hạn)
    /// #2 a1 ERP  Đang học, quá hạn (hạn 20/11)        #7 b2 ERP Chưa bắt đầu, quá hạn (hạn 21/11)
    /// #3 a2 SQL  Chốt không đạt 40 (hạn 25/11)        #8 b2 SQL Đang học — ghi danh 15/10, ngoài kỳ
    /// #4 a2 SQL  Học lại, chưa bắt đầu (hạn 2099)     #9 c1 SQL Hoàn thành — phòng E, ngoài phạm vi
    /// #5 a3 ERP  Rút học — không tính mẫu số
    /// Chương trình P: SQL bắt buộc, ERP tự chọn; giao a1 (Đạt), b1 (Đạt), a2 (chưa đạt, hạn 30/11 → quá hạn).
    /// </code>
    /// </summary>
    [Fact]
    public async Task S11_reports_match_expected_dataset_and_export_same_numbers()
    {
        var tm = await host.LoginAsync("qldt");
        var qldt = await UserIdAsync("qldt");
        var d = await NewDepartmentAsync();
        var d2 = await NewDepartmentAsync(d.DepartmentId);
        var e = await NewDepartmentAsync();
        var a = await NewUsersAsync(d.DepartmentId, 3);
        var b = await NewUsersAsync(d2.DepartmentId, 2);
        var c = await NewUsersAsync(e.DepartmentId, 1);
        var sql = await PublishedAsync("SQL-101");
        var erp = await PublishedAsync("ERP-101");
        var far = new DateOnly(2099, 1, 1);
        int pathId;
        await using (var ctx = db.CreateContext())
        {
            ctx.Enrollments.AddRange(
                E(a[0], sql, At(2026, 11, 2), EnrollmentStatus.Completed, new DateOnly(2026, 11, 30), 90, At(2026, 11, 10)),
                E(a[0], erp, At(2026, 11, 3), EnrollmentStatus.InProgress, new DateOnly(2026, 11, 20)),
                E(a[1], sql, At(2026, 11, 4), EnrollmentStatus.Closed, new DateOnly(2026, 11, 25), 40, finalizedBy: qldt),
                E(a[1], sql, At(2026, 11, 26), EnrollmentStatus.NotStarted, far),
                E(a[2], erp, At(2026, 11, 5), EnrollmentStatus.Withdrawn, far),
                E(b[0], sql, At(2026, 11, 6), EnrollmentStatus.Completed, null, 70, At(2026, 11, 15)),
                E(b[1], erp, At(2026, 11, 7), EnrollmentStatus.NotStarted, new DateOnly(2026, 11, 21)),
                E(b[1], sql, At(2026, 10, 15), EnrollmentStatus.InProgress, far),
                E(c[0], sql, At(2026, 11, 8), EnrollmentStatus.Completed, null, 100, At(2026, 11, 9)));
            var path = new LearningPath { Code = $"RP{Suffix()}", Name = "Chương trình báo cáo", Status = PathStatus.Active, CreatedAt = At(2026, 10, 1) };
            ctx.LearningPaths.Add(path);
            await ctx.SaveChangesAsync();
            pathId = path.LearningPathId;
            ctx.LearningPathCourses.AddRange(
                new LearningPathCourse { LearningPathId = pathId, CourseId = sql.CourseId, SortOrder = 1, IsRequired = true },
                new LearningPathCourse { LearningPathId = pathId, CourseId = erp.CourseId, SortOrder = 2, IsRequired = false });
            var batch = Guid.NewGuid();
            ctx.TrainingAssignments.AddRange(new[] { (a[0], far), (b[0], far), (a[1], new DateOnly(2026, 11, 30)) }.Select(x => new TrainingAssignment
            {
                BatchId = batch, Mode = AssignmentModes.Assign, LearningPathId = pathId, TargetType = TargetTypes.User, TargetId = x.Item1.UserId,
                DueDate = x.Item2, Status = AssignmentStatus.Active, CreatedAt = At(2026, 11, 1), CreatedBy = qldt,
            }));
            await ctx.SaveChangesAsync();
        }
        var dq = $"departmentId={d.DepartmentId}";

        // ── FR06-01 Triển khai ──
        var dep = await Ok<DeploymentReport>(await tm.GetAsync($"/api/reports/deployment?{Nov}&{dq}"));
        dep.Totals.Should().Match<DeploymentRow>(t => t.Total == 6 && t.Learners == 4 && t.NotStarted == 2 && t.InProgress == 1 && t.Completed == 2
            && t.Closed == 1 && t.Overdue == 2 && t.Excluded == 1 && t.CompletionRate == 33.3m && t.OverdueRate == 40.0m);
        dep.Rows.Should().HaveCount(2);
        dep.Rows.Single(r => r.CourseCode == "SQL-101").Should().Match<DeploymentRow>(r => r.Total == 4 && r.Learners == 3 && r.NotStarted == 1
            && r.Completed == 2 && r.Closed == 1 && r.Overdue == 0 && r.Excluded == 0 && r.CompletionRate == 50.0m && r.OverdueRate == 0.0m);
        dep.Rows.Single(r => r.CourseCode == "ERP-101").Should().Match<DeploymentRow>(r => r.Total == 2 && r.Learners == 2 && r.NotStarted == 1
            && r.InProgress == 1 && r.Completed == 0 && r.Overdue == 2 && r.Excluded == 1 && r.CompletionRate == 0.0m && r.OverdueRate == 100.0m);
        // Phòng con riêng; không lọc kỳ thì thêm ghi danh tháng 10; hình thức Blended → rỗng, tỷ lệ không có (không phải 0%)
        (await Ok<DeploymentReport>(await tm.GetAsync($"/api/reports/deployment?{Nov}&departmentId={d2.DepartmentId}"))).Totals.Total.Should().Be(2);
        (await Ok<DeploymentReport>(await tm.GetAsync($"/api/reports/deployment?{dq}"))).Totals.Total.Should().Be(7);
        var blended = await Ok<DeploymentReport>(await tm.GetAsync($"/api/reports/deployment?{Nov}&{dq}&deliveryMode=BLENDED"));
        blended.Rows.Should().BeEmpty();
        blended.Totals.CompletionRate.Should().BeNull();
        (await Ok<DeploymentReport>(await tm.GetAsync($"/api/reports/deployment?{Nov}&{dq}&courseId={erp.CourseId}"))).Totals.Total.Should().Be(2);
        (await tm.GetAsync($"/api/reports/deployment?from=2026-12-01&to=2026-11-01")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // ── FR06-02 Kết quả ──
        var res = await Ok<ResultReport>(await tm.GetAsync($"/api/reports/results?{Nov}&{dq}"));
        res.Totals.Should().Match<ResultRow>(t => t.Total == 6 && t.Completed == 2 && t.Evaluated == 3 && t.Passed == 2 && t.Failed == 1
            && t.AverageScore == 66.67m && t.CompletionRate == 33.3m && t.PassRate == 66.7m);
        res.Rows.Single(r => r.CourseCode == "SQL-101").Should().Match<ResultRow>(r => r.Total == 4 && r.Evaluated == 3 && r.PassRate == 66.7m
            && r.AverageScore == 66.67m && r.CompletionRate == 50.0m);
        res.Rows.Single(r => r.CourseCode == "ERP-101").Should().Match<ResultRow>(r => r.Evaluated == 0 && r.PassRate == null && r.AverageScore == null);
        var detail = await Ok<CourseResultDetail>(await tm.GetAsync($"/api/reports/results/courses/{sql.CourseId}?{Nov}&{dq}"));
        detail.Summary.Total.Should().Be(4);
        detail.Learners.Should().HaveCount(4);
        detail.Learners.Where(l => l.EmployeeCode == a[1].EmployeeCode).Select(l => l.Status)
            .Should().BeEquivalentTo([EnrollmentStatus.Closed, EnrollmentStatus.NotStarted]); // hai lần học, không ghi đè

        // ── FR06-03 Phòng ban và chương trình (phân biệt hoàn thành khóa / hoàn thành chương trình) ──
        var depts = await Ok<DepartmentReport>(await tm.GetAsync($"/api/reports/departments?{Nov}&{dq}"));
        depts.Rows.Should().HaveCount(2);
        depts.Rows.Single(r => r.DepartmentId == d.DepartmentId).Should().Match<DepartmentRow>(r => r.Learners == 2 && r.Total == 4 && r.Completed == 1
            && r.Overdue == 1 && r.CompletionRate == 25.0m && r.PathAssigned == 2 && r.PathCompleted == 1 && r.PathOverdue == 1 && r.PathCompletionRate == 50.0m);
        depts.Rows.Single(r => r.DepartmentId == d2.DepartmentId).Should().Match<DepartmentRow>(r => r.Learners == 2 && r.Total == 2 && r.Completed == 1
            && r.CompletionRate == 50.0m && r.PathAssigned == 1 && r.PathCompleted == 1 && r.PathOverdue == 0);
        depts.Totals.Should().Match<DepartmentRow>(t => t.Total == 6 && t.Learners == 4 && t.PathAssigned == 3 && t.PathCompleted == 2
            && t.PathCompletionRate == 66.7m);
        var paths = await Ok<PathReport>(await tm.GetAsync($"/api/reports/paths?{Nov}&{dq}&learningPathId={pathId}"));
        paths.Rows.Should().ContainSingle().Which.Should().Match<PathRow>(p => p.Assigned == 3 && p.Completed == 2 && p.Overdue == 1
            && p.InProgress == 0 && p.RequiredCourses == 1 && p.CompletionRate == 66.7m);
        // Kỳ tháng 12 → lượt giao ngày 01/11 không thuộc kỳ
        (await Ok<PathReport>(await tm.GetAsync($"/api/reports/paths?from=2026-12-01&to=2026-12-31&{dq}&learningPathId={pathId}"))).Rows.Should().BeEmpty();

        // ── Dashboard: KPI có tử số, mẫu số ──
        var dash = await Ok<DashboardView>(await tm.GetAsync($"/api/reports/dashboard?{Nov}&{dq}"));
        dash.Enrollments.Should().Be(6);
        dash.Learners.Should().Be(4);
        var k = dash.Kpis.ToDictionary(x => x.Code);
        k["KPI-01"].Numerator.Should().Be(6);
        k["KPI-02"].Should().Match<KpiValue>(x => x.Numerator == 2 && x.Denominator == 6 && x.Rate == 33.3m);
        k["KPI-03"].Should().Match<KpiValue>(x => x.Numerator == 2 && x.Denominator == 3 && x.Rate == 66.7m);
        k["KPI-04"].Should().Match<KpiValue>(x => x.Numerator == 2 && x.Denominator == 5 && x.Rate == 40.0m);
        k["KPI-05"].Should().Match<KpiValue>(x => x.Denominator == 0 && x.Rate == null);
        k["KPI-06"].Should().Match<KpiValue>(x => x.Numerator == 2 && x.Denominator == 3 && x.Rate == 66.7m);
        dash.Months.Should().ContainSingle(); // kỳ 01–30/11 → chỉ tháng 11
        dash.Months.Single(m => m.Month == 11).Should().Match<MonthPoint>(m => m.Enrolled == 6 && m.Completed == 2);
        dash.TopCourses.First().CourseCode.Should().Be("SQL-101");

        // ── FR06-05 Hồ sơ: NV xem của mình, QLĐT xem người khác; NV không xem người khác ──
        var a2 = await host.LoginAsync(a[1].Username);
        var mine = await Ok<TrainingProfile>(await a2.GetAsync("/api/my/profile"));
        mine.Enrollments.Should().HaveCount(2);
        mine.Summary.Should().Match<ProfileSummary>(s => s.Total == 2 && s.Closed == 1 && s.Active == 1 && s.Completed == 0 && s.AverageScore == 40m);
        mine.Paths.Should().ContainSingle().Which.Should().Match<ProfilePath>(p => !p.IsCompleted && p.IsOverdue && p.RequiredCount == 1);
        (await a2.GetAsync($"/api/reports/learners/{a[0].UserId}/profile")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await a2.GetAsync($"/api/reports/deployment")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var p1 = await Ok<TrainingProfile>(await tm.GetAsync($"/api/reports/learners/{a[0].UserId}/profile"));
        p1.Summary.Should().Match<ProfileSummary>(s => s.Total == 2 && s.Completed == 1 && s.Overdue == 1 && s.CompletedHours == 6m);
        p1.Paths.Should().ContainSingle().Which.IsCompleted.Should().BeTrue();

        // ── FR06-06 XLSX: tiêu đề cột, số liệu khớp màn hình, ghi nhật ký ──
        var xlsx = await tm.GetAsync($"/api/reports/deployment/export?{Nov}&{dq}");
        xlsx.StatusCode.Should().Be(HttpStatusCode.OK);
        xlsx.Content.Headers.ContentType!.MediaType.Should().Be(XlsxExport.ContentType);
        using (var wb = new XLWorkbook(await xlsx.Content.ReadAsStreamAsync()))
        {
            var ws = wb.Worksheet(1);
            var header = ws.RowsUsed().First(r => r.Cell(1).GetString() == "Mã khóa");
            header.Cell(6).GetString().Should().Be("Lượt ghi danh hợp lệ");
            var totalRow = ws.RowsUsed().Single(r => r.Cell(1).GetString() == "Tổng");
            totalRow.Cell(6).GetValue<int>().Should().Be(6);
            totalRow.Cell(13).GetValue<decimal>().Should().Be(33.3m);
            ws.Column(1).CellsUsed().Should().Contain(x => x.GetString().Contains("Phòng báo cáo") && x.GetString().Contains("gồm phòng ban con"));
        }
        var detailXlsx = await tm.GetAsync($"/api/reports/enrollments/export?{Nov}&{dq}");
        using (var wb = new XLWorkbook(await detailXlsx.Content.ReadAsStreamAsync()))
        {
            var ws = wb.Worksheet(1);
            var header = ws.RowsUsed().First(r => r.Cell(1).GetString() == "Mã ghi danh").RowNumber();
            (ws.LastRowUsed()!.RowNumber() - header).Should().Be(7); // 6 hợp lệ + 1 rút học
            ws.Cell(header + 1, 12).DataType.Should().Be(XLDataType.DateTime);
        }
        (await a2.GetAsync("/api/my/profile/export")).StatusCode.Should().Be(HttpStatusCode.OK);
        await using (var ctx = db.CreateContext())
            (await ctx.AuditLogs.CountAsync(l => l.Action == "REPORT_EXPORT" && l.UserId == qldt && l.Note!.StartsWith("chi-tiet-ghi-danh"))).Should().BeGreaterThan(0);
    }

    /// <summary>FR06-04: báo cáo lớp cho GV phụ trách (GV khác 403), tham dự KPI-05, điểm TB, bài chờ chấm.</summary>
    [Fact]
    public async Task S11_class_report_scoped_to_instructor_and_attendance_kpi()
    {
        var tm = await host.LoginAsync("qldt");
        var dept = await NewDepartmentAsync();
        var users = await NewUsersAsync(dept.DepartmentId, 3);
        var tk = (await tm.GetFromJsonAsync<List<ClassSource>>("/api/classes/sources"))!.Single(s => s.CourseCode == "TK-201");
        var start = Today.AddDays(900 + Random.Shared.Next(0, 600));
        var cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync("/api/classes",
            new CreateClassRequest(tk.CourseVersionId, $"TK11-{Suffix()}", "Lớp báo cáo S11", start, start.AddDays(5), 10)));
        var minh = await UserIdAsync("gv.minh");
        cls = await Ok<ClassDetail>(await tm.PutAsJsonAsync($"/api/classes/{cls.ClassId}/instructors", new SetClassInstructorsRequest([new(minh, true)])));
        foreach (var act in cls.SessionActivities)
        {
            var from = start.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc) - ClassRules.LocalOffset;
            cls = await Ok<ClassDetail>(await tm.PostAsJsonAsync($"/api/classes/{cls.ClassId}/sessions",
                new SessionRequest(act.ActivityId, minh, from, from.AddHours(3), "Phòng S11", null, null)));
        }
        await Ok<BatchListItem>(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(null, cls.ClassId, TargetTypes.Department, [dept.DepartmentId], null, DateTime.UtcNow.AddDays(10))));
        var ids = new List<int>();
        foreach (var u in users)
        {
            var me = await host.LoginAsync(u.Username);
            ids.Add((await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(cls.CourseId, cls.ClassId)))).EnrollmentId);
        }
        var session = cls.Sessions.Single();
        await using (var ctx = db.CreateContext())
        {
            var s = await ctx.ClassSessions.SingleAsync(x => x.SessionId == session.SessionId);
            s.StartTime = DateTime.UtcNow.AddHours(-3);
            s.EndTime = DateTime.UtcNow.AddHours(-1);
            await ctx.SaveChangesAsync();
        }
        var gv = await host.LoginAsync("gv.minh");
        await Ok<SessionAttendanceView>(await gv.PutAsJsonAsync($"/api/classes/{cls.ClassId}/sessions/{session.SessionId}/attendance",
            new SaveAttendanceRequest([new(ids[0], AttendanceStatus.Present, null), new(ids[1], AttendanceStatus.Absent, null),
                new(ids[2], AttendanceStatus.Present, "Đi muộn")])));
        // Học viên 1 nộp bài, GV chấm 80; học viên 2 nộp, chưa chấm
        var assignId = await AssignmentActivityAsync(cls.CourseVersionId);
        foreach (var (u, eid) in new[] { (users[0], ids[0]), (users[1], ids[1]) })
        {
            var me = await host.LoginAsync(u.Username);
            var form = new MultipartFormDataContent();
            var file = new ByteArrayContent(TestFiles.Pdf("bai lam"));
            file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(file, "file", "bai.pdf");
            await Ok<AssignmentOverview>(await me.PostAsync($"/api/learn/{eid}/activities/{assignId}/submissions", form));
        }
        var sub = (await gv.GetFromJsonAsync<PagedResult<GradingRow>>($"/api/grading/submissions?classId={cls.ClassId}&status=SUBMITTED"))!
            .Items.Single(r => r.EnrollmentId == ids[0]).SubmissionId;
        await Ok<GradingRow>(await gv.PutAsJsonAsync($"/api/grading/submissions/{sub}/grade", new GradeRequest(80, null)));

        // GV phụ trách thấy lớp trong danh sách và chi tiết
        var list = await Ok<List<ClassReportRow>>(await gv.GetAsync("/api/reports/classes"));
        var row = list.Single(r => r.ClassId == cls.ClassId);
        row.Should().Match<ClassReportRow>(r => r.Learners == 3 && r.AttendanceRequired == 3 && r.AttendanceAttended == 2
            && r.AttendanceRate == 66.7m && r.PendingGrading == 1 && r.Completed == 0);
        var detail = await Ok<ClassReportDetail>(await gv.GetAsync($"/api/reports/classes/{cls.ClassId}"));
        detail.Learners.Should().HaveCount(3);
        detail.Learners.Single(l => l.EnrollmentId == ids[0]).Should().Match<ClassLearnerRow>(l => l.SessionsAttended == 1 && l.AttendanceRate == 100.0m
            && l.AssessmentAverage == 80m && l.PendingGrading == 0);
        detail.Learners.Single(l => l.EnrollmentId == ids[1]).Should().Match<ClassLearnerRow>(l => l.SessionsAbsent == 1 && l.AttendanceRate == 0.0m
            && l.PendingGrading == 1 && l.AssessmentAverage == null);
        // Số liệu tổng khớp chi tiết từng học viên
        detail.Learners.Sum(l => l.SessionsAttended).Should().Be(detail.Summary.AttendanceAttended);
        (await gv.GetAsync($"/api/reports/classes/{cls.ClassId}/export")).StatusCode.Should().Be(HttpStatusCode.OK);

        // GV khác: không thấy lớp, 403 khi mở; GV không xem báo cáo QLĐT
        var lan = await host.LoginAsync("gv.lan");
        (await Ok<List<ClassReportRow>>(await lan.GetAsync("/api/reports/classes"))).Should().NotContain(r => r.ClassId == cls.ClassId);
        (await lan.GetAsync($"/api/reports/classes/{cls.ClassId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await lan.GetAsync($"/api/reports/classes/{cls.ClassId}/export")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await gv.GetAsync("/api/reports/dashboard")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // KPI-05 trên dashboard của QLĐT theo phòng ban = 2/3
        var dash = await Ok<DashboardView>(await tm.GetAsync($"/api/reports/dashboard?departmentId={dept.DepartmentId}"));
        dash.Kpis.Single(x => x.Code == "KPI-05").Should().Match<KpiValue>(x => x.Numerator == 2 && x.Denominator == 3 && x.Rate == 66.7m);
    }

    private async Task<int> AssignmentActivityAsync(int versionId)
    {
        await using var ctx = db.CreateContext();
        return await ctx.LearningActivities.Where(a => a.CourseVersionId == versionId && a.ActivityType == ActivityTypes.Assignment)
            .Select(a => a.ActivityId).SingleAsync();
    }

    /// <summary>
    /// Mẫu nhỏ (200 nhân viên × 2 khóa = 400 ghi danh, chèn bằng SQL): số liệu gom nhóm trên máy chủ đúng và tệp xuất chi tiết đủ dòng.
    /// Không đo hiệu năng 10.000 dòng (NFR-P02) trong bộ test tự động — để dành cho k6/kiểm thử tay.
    /// </summary>
    [Fact]
    public async Task S11_bulk_sample_aggregates_and_exports_every_row()
    {
        const int people = 200;
        var tm = await host.LoginAsync("qldt");
        var dept = await NewDepartmentAsync();
        var qldt = await UserIdAsync("qldt");
        var sql = await PublishedAsync("SQL-101");
        var erp = await PublishedAsync("ERP-101");
        var code = $"K{Suffix()}";
        await using (var ctx = db.CreateContext())
        {
            await ctx.Database.ExecuteSqlInterpolatedAsync($"""
                WITH n AS (SELECT TOP ({people}) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
                INSERT INTO dbo.Users (EmployeeCode, Username, PasswordHash, FullName, Email, DepartmentId, Status, FailedLoginCount, CreatedAt)
                SELECT CONCAT({code}, FORMAT(i, '000')), CONCAT(LOWER({code}), '.', i), 'x', CONCAT(N'Nhân viên mẫu ', i),
                       CONCAT(LOWER({code}), '.', i, '@bravo.test'), {dept.DepartmentId}, 'ACTIVE', 0, SYSUTCDATETIME()
                FROM n;
                """);
            foreach (var (courseId, versionId) in new[] { sql, erp })
                await ctx.Database.ExecuteSqlInterpolatedAsync($"""
                    WITH u AS (SELECT UserId, ROW_NUMBER() OVER (ORDER BY UserId) AS i FROM dbo.Users WHERE DepartmentId = {dept.DepartmentId}),
                    s AS (SELECT UserId, i, CASE i % 4 WHEN 0 THEN 'COMPLETED' WHEN 1 THEN 'IN_PROGRESS' WHEN 2 THEN 'NOT_STARTED' ELSE 'CLOSED' END AS St FROM u)
                    INSERT INTO dbo.Enrollments (UserId, CourseId, CourseVersionId, Source, EnrolledAt, StartedAt, DueDate, Status, ProgressPercent,
                                                 CompletedAt, Result, FinalScore, FinalizedBy, FinalizedAt, CreatedAt)
                    SELECT UserId, {courseId}, {versionId}, 'SELF', DATEADD(MINUTE, -i, SYSUTCDATETIME()), NULL,
                           CASE St WHEN 'IN_PROGRESS' THEN DATEADD(DAY, -10, CAST(SYSUTCDATETIME() AS date)) ELSE '2099-01-01' END,
                           St, CASE St WHEN 'COMPLETED' THEN 100 ELSE 0 END,
                           CASE St WHEN 'COMPLETED' THEN SYSUTCDATETIME() END,
                           CASE St WHEN 'COMPLETED' THEN 'PASSED' WHEN 'CLOSED' THEN 'FAILED' END,
                           CASE St WHEN 'COMPLETED' THEN 80 WHEN 'CLOSED' THEN 50 END,
                           CASE St WHEN 'CLOSED' THEN {qldt} END, CASE St WHEN 'CLOSED' THEN SYSUTCDATETIME() END,
                           SYSUTCDATETIME()
                    FROM s;
                    """);
        }
        var dq = $"departmentId={dept.DepartmentId}";
        const int total = people * 2, quarter = total / 4;
        var dep = await Ok<DeploymentReport>(await tm.GetAsync($"/api/reports/deployment?{dq}"));
        dep.Totals.Should().Match<DeploymentRow>(t => t.Total == total && t.Learners == people && t.Completed == quarter && t.Closed == quarter
            && t.NotStarted == quarter && t.InProgress == quarter && t.Overdue == quarter && t.CompletionRate == 25.0m && t.OverdueRate == 25.0m);
        var res = await Ok<ResultReport>(await tm.GetAsync($"/api/reports/results?{dq}"));
        res.Totals.Should().Match<ResultRow>(t => t.Evaluated == 2 * quarter && t.PassRate == 50.0m && t.AverageScore == 65m);
        (await Ok<DashboardView>(await tm.GetAsync($"/api/reports/dashboard?{dq}"))).Kpis.Single(k => k.Code == "KPI-04")
            .Should().Match<KpiValue>(k => k.Numerator == quarter && k.Denominator == total && k.Rate == 25.0m);

        var xlsx = await tm.GetAsync($"/api/reports/enrollments/export?{dq}");
        xlsx.EnsureSuccessStatusCode();
        using var wb = new XLWorkbook(await xlsx.Content.ReadAsStreamAsync());
        var ws = wb.Worksheet(1);
        var header = ws.RowsUsed().First(r => r.Cell(1).GetString() == "Mã ghi danh").RowNumber();
        (ws.LastRowUsed()!.RowNumber() - header).Should().Be(total);
    }
}
