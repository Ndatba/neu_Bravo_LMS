using System.Net;
using System.Net.Http.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Data.Seed;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Courses;
using BravoLms.Api.Features.Documents;
using BravoLms.Api.Features.Learning;
using BravoLms.Api.Features.Reports;
using BravoLms.Api.Features.Training;
using ClosedXML.Excel;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Tests;

/// <summary>
/// Các màn của Quản lý đào tạo: bộ lọc danh sách, bảng việc cần xử lý khớp danh sách mở ra, số liệu đợt giao/mở đăng ký
/// và xuất báo cáo theo biểu mẫu (Excel, PDF, xem trước).
/// </summary>
[Collection("db")]
public class ManagerScreensTests(DatabaseFixture db, ApiTestHost host) : IClassFixture<ApiTestHost>
{
    private static string Suffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    private static async Task<T> Ok<T>(HttpResponseMessage res)
    {
        res.IsSuccessStatusCode.Should().BeTrue(await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<PagedResult<T>> Page<T>(HttpClient c, string url) => await Ok<PagedResult<T>>(await c.GetAsync(url));

    /// <summary>Mọi phần tử thỏa điều kiện; danh sách rỗng vẫn đạt (bộ dữ liệu chung thay đổi theo thứ tự chạy test).</summary>
    private static void Every<T>(IEnumerable<T> items, Func<T, bool> ok) => items.Where(x => !ok(x)).Should().BeEmpty();

    private async Task<(Department Dept, User[] Users)> NewTeamAsync(int count)
    {
        await using var ctx = db.CreateContext();
        var code = $"M{Suffix()}";
        var d = new Department { Code = code, Name = $"Phòng màn hình {code}" };
        ctx.Departments.Add(d);
        await ctx.SaveChangesAsync();
        var hash = new PasswordHasher<User>().HashPassword(new User(), DevSeeder.DemoPassword);
        var users = Enumerable.Range(1, count).Select(i => new User
        {
            EmployeeCode = $"{code}{i:00}", Username = $"{code.ToLowerInvariant()}.{i:00}", FullName = $"Học viên {code} {i:00}",
            Email = $"{code.ToLowerInvariant()}.{i:00}@bravo.test", DepartmentId = d.DepartmentId, PasswordHash = hash,
            PasswordChangedAt = DateTime.UtcNow.AddDays(-1), CreatedAt = DateTime.UtcNow,
            Roles = [new UserRole { RoleCode = RoleCodes.Employee, GrantedAt = DateTime.UtcNow }],
        }).ToArray();
        ctx.Users.AddRange(users);
        await ctx.SaveChangesAsync();
        return (d, users);
    }

    [Fact(DisplayName = "Bộ lọc khóa đào tạo, lớp, tài liệu, ghi danh, hồ sơ: các nhóm loại trừ nhau cộng lại bằng toàn bộ")]
    public async Task List_filters_partition_the_data()
    {
        var tm = await host.LoginAsync("qldt");

        var courses = await Page<CourseListItem>(tm, "/api/courses?pageSize=200");
        var published = await Page<CourseListItem>(tm, "/api/courses?pageSize=200&hasPublished=true");
        var unpublished = await Page<CourseListItem>(tm, "/api/courses?pageSize=200&hasPublished=false");
        Every(published.Items, c => c.PublishedVersionNo != null);
        Every(unpublished.Items, c => c.PublishedVersionNo == null);
        (published.Total + unpublished.Total).Should().Be(courses.Total);
        Every((await Page<CourseListItem>(tm, "/api/courses?pageSize=200&latestStatus=PUBLISHED")).Items, c => c.LatestVersionStatus == "PUBLISHED");
        var lan = courses.Items.SelectMany(c => c.Instructors).First();
        (await Page<CourseListItem>(tm, $"/api/courses?pageSize=200&instructorId={lan.UserId}")).Items
            .Should().NotBeEmpty().And.OnlyContain(c => c.Instructors.Any(i => i.UserId == lan.UserId));
        Every((await Page<CourseListItem>(tm, "/api/courses?pageSize=200&instructorId=0")).Items, c => c.Instructors.Length == 0);

        var classes = await Page<ClassListItem>(tm, "/api/classes?pageSize=200");
        (await Page<ClassListItem>(tm, "/api/classes?pageSize=200&seats=FULL")).Total
            .Should().Be(classes.Items.Count(c => c.Capacity != null && c.EnrolledCount >= c.Capacity));
        Every((await Page<ClassListItem>(tm, "/api/classes?pageSize=200&seats=UNLIMITED")).Items, c => c.Capacity == null);
        // Lớp có buổi sắp tới đứng trước, buổi gần nhất lên đầu
        var upcoming = classes.Items.Where(c => c.Status is not ("COMPLETED" or "CANCELLED")).Select(c => c.NextSessionAt).ToList();
        Every(upcoming.SkipWhile(x => x != null), x => x == null);
        upcoming.TakeWhile(x => x != null).Should().BeInAscendingOrder();

        var docs = await Page<DocumentListItem>(tm, "/api/documents/manage?pageSize=200");
        var restricted = await Page<DocumentListItem>(tm, "/api/documents/manage?pageSize=200&visibility=RESTRICTED");
        Every(restricted.Items, d => d.Visibility == "RESTRICTED" && d.AccessDepartments.Length + d.AccessRoles.Length > 0);
        (restricted.Total + (await Page<DocumentListItem>(tm, "/api/documents/manage?visibility=ALL")).Total).Should().Be(docs.Total);
        Every((await Page<DocumentListItem>(tm, "/api/documents/manage?pageSize=200&openStatus=NONE")).Items, d => d.OpenVersionNo == null);
        Every((await Page<DocumentListItem>(tm, "/api/documents/manage?pageSize=200&format=pdf")).Items, d => (d.FileName ?? d.OpenFileName)!.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase));

        var all = (await Page<EnrollmentListItem>(tm, "/api/enrollments")).Total;
        var valid = await Page<EnrollmentListItem>(tm, "/api/enrollments?status=VALID&pageSize=100");
        Every(valid.Items, e => e.Status != "WITHDRAWN" && e.Status != "CANCELLED");
        (valid.Total + (await Page<EnrollmentListItem>(tm, "/api/enrollments?status=EXCLUDED")).Total).Should().Be(all);
        var byResult = 0;
        foreach (var r in new[] { "PASSED", "FAILED", "NONE" }) byResult += (await Page<EnrollmentListItem>(tm, $"/api/enrollments?result={r}")).Total;
        byResult.Should().Be(all);
        Every(valid.Items, e => e.DoneActivities <= e.TotalActivities);
        // Hợp lệ ở danh sách ghi danh = lượt ghi danh của báo cáo (KPI-01)
        (await Ok<DashboardView>(await tm.GetAsync("/api/reports/dashboard"))).Enrollments.Should().Be(valid.Total);

        var learners = (await Page<LearnerRow>(tm, "/api/reports/learners")).Total;
        var any = await Page<LearnerRow>(tm, "/api/reports/learners?has=ANY&sort=TOTAL&pageSize=100");
        Every(any.Items, l => l.Total > 0 && l.Total == l.NotStarted + l.InProgress + l.Completed + l.Closed);
        any.Items.Select(l => l.Total).Should().BeInDescendingOrder();
        (any.Total + (await Page<LearnerRow>(tm, "/api/reports/learners?has=NONE")).Total).Should().Be(learners);
    }

    [Fact(DisplayName = "Việc cần xử lý: mỗi số bằng tổng của danh sách mở ra; chỉ QLĐT xem được")]
    public async Task Work_queue_matches_lists()
    {
        var tm = await host.LoginAsync("qldt");
        var w = await Ok<WorkQueue>(await tm.GetAsync("/api/reports/work-queue"));
        w.DocumentsPending.Should().Be((await Page<DocumentListItem>(tm, "/api/documents/manage?pendingReview=true")).Total);
        w.ClassesDraft.Should().Be((await Page<ClassListItem>(tm, "/api/classes?status=DRAFT")).Total);
        w.ClassesToFinalize.Should().Be((await Page<ClassListItem>(tm, "/api/classes?needsFinalize=true")).Total);
        w.EnrollmentsOverdue.Should().Be((await Page<EnrollmentListItem>(tm, "/api/enrollments?overdue=true")).Total);
        await using (var ctx = db.CreateContext())
            w.VersionsPending.Should().Be(await ctx.CourseVersions.CountAsync(v => v.Status == VersionStatus.Pending));
        (await (await host.LoginAsync("gv.minh")).GetAsync("/api/reports/work-queue")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "Đợt mở đăng ký đếm đúng lượt đăng ký và trạng thái; chương trình lọc theo đã/chưa triển khai")]
    public async Task Batches_and_path_people()
    {
        var tm = await host.LoginAsync("qldt");
        var (dept, users) = await NewTeamAsync(2);
        var opts = await Ok<AssignOptions>(await tm.GetAsync("/api/assignments/options"));
        var course = opts.Courses.First(c => c.Code == "ERP-101");

        var open = await Ok<BatchListItem>(await tm.PostAsJsonAsync("/api/assignments/open",
            new OpenRequest(course.CourseId, null, TargetTypes.Department, [dept.DepartmentId], null, DateTime.UtcNow.AddDays(5))));
        open.State.Should().Be("OPEN");
        var me = await host.LoginAsync(users[0].Username);
        await Ok<RegisterResult>(await me.PostAsJsonAsync("/api/catalog/register", new RegisterRequest(course.CourseId, null)));
        async Task<BatchListItem> Find(string query) =>
            (await Page<BatchListItem>(tm, $"/api/assignments?mode=OPEN&pageSize=100&{query}")).Items.Single(b => b.BatchId == open.BatchId);
        (await Find("state=OPEN&contentType=COURSE")).Should().Match<BatchListItem>(b => b.RegisteredCount == 1 && b.SeatsLeft == null);
        (await Page<BatchListItem>(tm, "/api/assignments?mode=OPEN&pageSize=100&contentType=CLASS")).Items.Should().NotContain(b => b.BatchId == open.BatchId);
        var report = await Ok<BatchReportRow[]>(await tm.GetAsync($"/api/reports/deployment/batches?departmentId={dept.DepartmentId}"));
        report.Single(b => b.BatchId == open.BatchId).Should().Match<BatchReportRow>(b => b.Enrollments == 1 && b.People == null && b.State == "OPEN");

        (await tm.PostAsJsonAsync($"/api/assignments/batches/{open.BatchId}/cancel", new CancelBatchRequest("Đóng sớm"))).EnsureSuccessStatusCode();
        (await Find("state=CANCELLED")).State.Should().Be("CANCELLED");
        // Ghi danh tự đăng ký không bị hủy theo đợt mở
        (await Page<EnrollmentListItem>(tm, $"/api/enrollments?departmentId={dept.DepartmentId}&status=VALID")).Total.Should().Be(1);

        // Giao thêm một người: số nhân viên được giao tăng đúng một
        var path = opts.Paths.First();
        int before = (await Page<PathListItem>(tm, "/api/learning-paths?pageSize=200")).Items.Single(p => p.LearningPathId == path.LearningPathId).AssignedCount;
        var extra = new TrainingAssignment
        {
            BatchId = Guid.NewGuid(), Mode = AssignmentModes.Assign, LearningPathId = path.LearningPathId, TargetType = TargetTypes.User,
            TargetId = users[1].UserId, TargetLabel = "Kiểm thử", CreatedAt = DateTime.UtcNow,
        };
        await using var setup = db.CreateContext();
        setup.TrainingAssignments.Add(extra);
        await setup.SaveChangesAsync();
        var deployed = await Page<PathListItem>(tm, "/api/learning-paths?pageSize=200&deployed=true");
        deployed.Items.Should().OnlyContain(p => p.AssignedCount > 0);
        deployed.Items.Single(p => p.LearningPathId == path.LearningPathId).AssignedCount.Should().Be(before + 1);
        // Chương trình mẫu dùng chung với test khác: trả lại như cũ
        setup.TrainingAssignments.Remove(extra);
        await setup.SaveChangesAsync();
    }

    [Fact(DisplayName = "Xuất báo cáo: xem trước không ghi nhật ký; Excel và PDF cùng mã biểu mẫu, cùng số dòng; GV không xuất được của QLĐT")]
    public async Task Exports_share_one_document()
    {
        var tm = await host.LoginAsync("qldt");
        async Task<int> Logged()
        {
            await using var ctx = db.CreateContext();
            return await ctx.AuditLogs.CountAsync(l => l.Action == "REPORT_EXPORT");
        }

        var profile = (await Page<LearnerRow>(tm, "/api/reports/learners?has=ANY")).Items[0].UserId;
        foreach (var (url, code, detail) in new[]
                 {
                     ("dashboard", "BC-DT01", true), ("deployment", "BC-DT01", true), ("enrollments", "BC-DT01", false), ("results", "BC-DT02", true),
                     ("departments", "BC-DT03", true), ("paths", "BC-DT04", true), ("classes", "BC-DT05", true), ($"learners/{profile}/profile", "HS-DT01", false),
                 })
        {
            var start = await Logged();
            var path = $"/api/reports/{url}/export?detail={(detail ? "true" : "false")}";
            var preview = await Ok<PrintReport>(await tm.GetAsync($"{path}&format=preview"));
            preview.Code.Should().Be(code);
            preview.Sections.SelectMany(s => s.Tables).Should().OnlyContain(t => t.Rows.Length == 0);
            (await Logged()).Should().Be(start);

            var pdf = await Ok<PrintReport>(await tm.GetAsync($"{path}&format=pdf"));
            pdf.RowCount.Should().Be(preview.RowCount);
            pdf.FileName.Should().StartWith($"BRAVO_{code}");
            pdf.PreparedBy.Should().NotBeNullOrWhiteSpace();
            foreach (var t in pdf.Sections.SelectMany(s => s.Tables))
            {
                t.Rows.Length.Should().Be(t.RowCount + (t.HasTotal ? 1 : 0));
                t.Rows.Should().OnlyContain(r => r.Length == t.Columns.Length);
            }

            var xlsx = await tm.GetAsync(path);
            xlsx.StatusCode.Should().Be(HttpStatusCode.OK, await xlsx.Content.ReadAsStringAsync());
            xlsx.Content.Headers.ContentDisposition!.FileNameStar.Should().Be($"{pdf.FileName}.xlsx");
            using var wb = new XLWorkbook(await xlsx.Content.ReadAsStreamAsync());
            wb.Worksheets.Select(w => w.Name).Should().Equal(pdf.Sections.Select(s => s.Name));
            wb.Worksheets.Should().OnlyContain(w => w.PageSetup.PaperSize == XLPaperSize.A4Paper && w.Cell(3, 1).GetString().Contains(code));
            (await Logged()).Should().Be(start + 2);
        }

        (await tm.GetAsync("/api/reports/dashboard/export?format=docx")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var gv = await host.LoginAsync("gv.minh");
        (await gv.GetAsync("/api/reports/dashboard/export?format=pdf")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await gv.GetAsync("/api/reports/deployment/batches")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var own = await Ok<PrintReport>(await gv.GetAsync("/api/reports/classes/export?format=pdf"));
        own.Scope.Should().Contain("Phạm vi: lớp được phân công");
    }
}
