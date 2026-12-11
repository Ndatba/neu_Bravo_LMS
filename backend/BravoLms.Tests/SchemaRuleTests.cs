using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Tests;

/// <summary>
/// Kiểm tra CSDL tự chặn dữ liệu sai theo các quy tắc trong BRAVO-LMS-Dac-Ta-CSDL-27-Bang.md
/// (unique có lọc, khóa ngoại kép, CHECK). Mỗi test rollback nên không ảnh hưởng dữ liệu mẫu.
/// </summary>
[Collection("db")]
public class SchemaRuleTests(DatabaseFixture fx) : IAsyncLifetime
{
    private AppDbContext db = null!;

    public async Task InitializeAsync()
    {
        db = fx.CreateContext();
        await db.Database.BeginTransactionAsync();
    }

    public async Task DisposeAsync()
    {
        await db.Database.RollbackTransactionAsync();
        await db.DisposeAsync();
    }

    private Task<User> UserAsync(string username) => db.Users.SingleAsync(u => u.Username == username);
    private Task<Course> CourseAsync(string code) => db.Courses.Include(c => c.Versions).SingleAsync(c => c.Code == code);

    private static async Task<int> SqlErrorOf(Func<Task> act)
    {
        var ex = await act.Should().ThrowAsync<DbUpdateException>();
        return ex.Which.InnerException.Should().BeOfType<SqlException>().Subject.Number;
    }

    private const int UniqueViolation = 2601;
    private const int ConstraintViolation = 547; // FOREIGN KEY hoặc CHECK

    [Fact(DisplayName = "BR-15: không có 2 ghi danh đang hiệu lực cho cùng nhân viên + khóa")]
    public async Task Duplicate_active_enrollment_is_rejected()
    {
        var chi = await UserAsync("nv.chi");      // đang học SQL-101
        var sql = await CourseAsync("SQL-101");
        db.Enrollments.Add(new Enrollment
        {
            UserId = chi.UserId, CourseId = sql.CourseId, CourseVersionId = sql.Versions[0].CourseVersionId,
            Source = EnrollmentSources.Self,
        });
        (await SqlErrorOf(() => db.SaveChangesAsync())).Should().Be(UniqueViolation);
    }

    [Fact(DisplayName = "BR-15: được học lại khi ghi danh cũ đã kết thúc")]
    public async Task New_enrollment_allowed_after_previous_completed()
    {
        var an = await UserAsync("nv.an");        // đã hoàn thành SQL-101
        var sql = await CourseAsync("SQL-101");
        db.Enrollments.Add(new Enrollment
        {
            UserId = an.UserId, CourseId = sql.CourseId, CourseVersionId = sql.Versions[0].CourseVersionId,
            Source = EnrollmentSources.Self,
        });
        await db.SaveChangesAsync();
    }

    [Fact(DisplayName = "BR-02: ghi danh vào lớp của phiên bản khác bị chặn")]
    public async Task Enrollment_with_class_of_other_version_is_rejected()
    {
        var chi = await UserAsync("nv.chi");
        var erp = await CourseAsync("ERP-101");
        var cls = await db.Classes.SingleAsync(c => c.Code == "TK-201-2027-01"); // lớp của TK-201
        db.Enrollments.Add(new Enrollment
        {
            UserId = chi.UserId, CourseId = erp.CourseId, CourseVersionId = erp.Versions[0].CourseVersionId,
            ClassId = cls.ClassId, Source = EnrollmentSources.Self,
        });
        (await SqlErrorOf(() => db.SaveChangesAsync())).Should().Be(ConstraintViolation);
    }

    [Fact(DisplayName = "C-08: CourseId và CourseVersionId của ghi danh phải cùng khóa")]
    public async Task Enrollment_with_mismatched_course_is_rejected()
    {
        var chi = await UserAsync("nv.chi");
        var erp = await CourseAsync("ERP-101");
        var tk = await CourseAsync("TK-201");
        db.Enrollments.Add(new Enrollment
        {
            UserId = chi.UserId, CourseId = erp.CourseId, CourseVersionId = tk.Versions[0].CourseVersionId,
            Source = EnrollmentSources.Self,
        });
        (await SqlErrorOf(() => db.SaveChangesAsync())).Should().Be(ConstraintViolation);
    }

    [Fact(DisplayName = "BR-08: không điểm danh học viên ngoài lớp của buổi")]
    public async Task Attendance_for_enrollment_outside_class_is_rejected()
    {
        var session = await db.ClassSessions.FirstAsync();
        var chiSql = await db.Enrollments.SingleAsync(e => e.UserId == db.Users.Single(u => u.Username == "nv.chi").UserId);
        var gv = await UserAsync("gv.minh");
        db.Attendances.Add(new Attendance
        {
            SessionId = session.SessionId, EnrollmentId = chiSql.EnrollmentId, ClassId = session.ClassId,
            Status = AttendanceStatus.Present, RecordedBy = gv.UserId,
        });
        (await SqlErrorOf(() => db.SaveChangesAsync())).Should().Be(ConstraintViolation);
    }

    [Fact(DisplayName = "BR-07: tiến độ chỉ ghi cho hoạt động thuộc phiên bản đang học")]
    public async Task Progress_on_activity_of_other_version_is_rejected()
    {
        var chiSql = await db.Enrollments.SingleAsync(e => e.UserId == db.Users.Single(u => u.Username == "nv.chi").UserId);
        var erpActivity = await db.LearningActivities.FirstAsync(a => a.CourseVersionId != chiSql.CourseVersionId);
        db.ActivityProgress.Add(new ActivityProgress
        {
            EnrollmentId = chiSql.EnrollmentId, ActivityId = erpActivity.ActivityId, CourseVersionId = chiSql.CourseVersionId,
        });
        (await SqlErrorOf(() => db.SaveChangesAsync())).Should().Be(ConstraintViolation);
    }

    [Fact(DisplayName = "C-03: quiz bắt buộc có điểm đạt")]
    public async Task Quiz_without_pass_score_is_rejected()
    {
        var module = await db.Modules.FirstAsync();
        db.LearningActivities.Add(new LearningActivity
        {
            ModuleId = module.ModuleId, CourseVersionId = module.CourseVersionId, Title = "Quiz lỗi",
            ActivityType = ActivityTypes.Quiz, SortOrder = 99,
        });
        (await SqlErrorOf(() => db.SaveChangesAsync())).Should().Be(ConstraintViolation);
    }

    [Theory(DisplayName = "C-03: cột cấu hình phải khớp loại hoạt động")]
    [InlineData("VIDEO", "both")]        // vừa tệp riêng vừa tài liệu kho
    [InlineData("VIDEO", "none")]        // không có học liệu
    [InlineData("ASSIGNMENT", "none")]   // bài tập thiếu hướng dẫn
    [InlineData("SESSION", "score")]     // buổi học không có điểm đạt
    public async Task Activity_type_config_check(string type, string variant)
    {
        var module = await db.Modules.FirstAsync();
        var docVersion = await db.DocumentVersions.FirstAsync();
        var a = new LearningActivity
        {
            ModuleId = module.ModuleId, CourseVersionId = module.CourseVersionId, Title = "Sai cấu hình",
            ActivityType = type, SortOrder = 99,
        };
        switch (variant)
        {
            case "both": a.ContentPath = "x.mp4"; a.DocumentVersionId = docVersion.DocumentVersionId; break;
            case "none": if (type == "ASSIGNMENT") a.PassScore = 50; break;
            case "score": a.PassScore = 50; break;
        }
        db.LearningActivities.Add(a);
        (await SqlErrorOf(() => db.SaveChangesAsync())).Should().Be(ConstraintViolation);
    }

    [Fact(DisplayName = "Ghi danh COMPLETED phải có kết quả Đạt và ngày hoàn thành")]
    public async Task Completed_without_result_is_rejected()
    {
        var chiSql = await db.Enrollments.SingleAsync(e => e.UserId == db.Users.Single(u => u.Username == "nv.chi").UserId);
        chiSql.Status = EnrollmentStatus.Completed;
        (await SqlErrorOf(() => db.SaveChangesAsync())).Should().Be(ConstraintViolation);
    }

    [Fact(DisplayName = "BR-06: số ghi danh của lớp không vượt sức chứa")]
    public async Task Class_enrolled_count_over_capacity_is_rejected()
    {
        var cls = await db.Classes.SingleAsync(c => c.Code == "TK-201-2027-01");
        cls.EnrolledCount = cls.Capacity!.Value + 1;
        (await SqlErrorOf(() => db.SaveChangesAsync())).Should().Be(ConstraintViolation);
    }

    [Fact(DisplayName = "Mỗi khóa tối đa một phiên bản đang xuất bản")]
    public async Task Second_published_version_is_rejected()
    {
        var erp = await CourseAsync("ERP-101");
        db.CourseVersions.Add(new CourseVersion { CourseId = erp.CourseId, VersionNo = 2, Status = VersionStatus.Published });
        (await SqlErrorOf(() => db.SaveChangesAsync())).Should().Be(UniqueViolation);
    }

    [Fact(DisplayName = "BR-16: chương trình công nhận khóa đã Đạt từ trước (T3)")]
    public async Task Path_progress_recognizes_prior_result()
    {
        var an = await UserAsync("nv.an");
        var sql = await CourseAsync("SQL-101");
        // Mọi chương trình giao cho nv.an có chứa SQL-101 (mẫu ONB-TK và các chương trình test S6 tạo thêm) đều công nhận
        var rows = await db.Database
            .SqlQuery<PathRow>($"SELECT CAST(IsPassed AS bit) AS IsPassed, CAST(IsRecognizedFromOther AS bit) AS IsRecognizedFromOther FROM dbo.vw_PathProgress WHERE UserId = {an.UserId} AND CourseId = {sql.CourseId}")
            .ToListAsync();
        rows.Should().NotBeEmpty();
        rows.Should().OnlyContain(r => r.IsPassed && r.IsRecognizedFromOther);
    }

    public record PathRow(bool IsPassed, bool IsRecognizedFromOther);
}
