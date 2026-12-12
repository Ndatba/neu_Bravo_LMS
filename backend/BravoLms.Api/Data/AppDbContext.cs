using System.Linq.Expressions;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BravoLms.Api.Data;

/// <summary>
/// CSDL 27 bảng. Phần EF Core mô tả được (khóa, khóa ngoại đơn, CHECK, unique, unique có lọc, chỉ mục, mặc định)
/// cấu hình ở đây. Phần còn lại — khóa ngoại kép, unique làm đích cho khóa ngoại kép, 4 view báo cáo,
/// full-text — viết bằng SQL trong thư mục Data/Sql và được migration chạy (xem Migrations/*_DbObjects.cs).
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseVersion> CourseVersions => Set<CourseVersion>();
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<LearningActivity> LearningActivities => Set<LearningActivity>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<InstructorAssignment> InstructorAssignments => Set<InstructorAssignment>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentVersion> DocumentVersions => Set<DocumentVersion>();
    public DbSet<DocumentAccess> DocumentAccess => Set<DocumentAccess>();
    public DbSet<LearningPath> LearningPaths => Set<LearningPath>();
    public DbSet<LearningPathCourse> LearningPathCourses => Set<LearningPathCourse>();
    public DbSet<TrainingAssignment> TrainingAssignments => Set<TrainingAssignment>();
    public DbSet<Class> Classes => Set<Class>();
    public DbSet<ClassSession> ClassSessions => Set<ClassSession>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<ActivityProgress> ActivityProgress => Set<ActivityProgress>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<ForumPost> ForumPosts => Set<ForumPost>();

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        // Thời gian lưu UTC: đọc ra gắn Kind = Utc để JSON có hậu tố "Z" (trình duyệt không hiểu nhầm là giờ máy)
        b.Properties<DateTime>().HaveColumnType("datetime2(0)").HaveConversion<UtcConverter>();
        b.Properties<DateTime?>().HaveColumnType("datetime2(0)").HaveConversion<NullableUtcConverter>();
        b.Properties<decimal>().HavePrecision(5, 2);
    }

    private sealed class UtcConverter() : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private sealed class NullableUtcConverter() : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime?, DateTime?>(
        v => v.HasValue && v.Value.Kind == DateTimeKind.Local ? v.Value.ToUniversalTime() : v,
        v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    // ---------- tiện ích ----------
    private static string In(string col, IEnumerable<string> values) =>
        $"[{col}] IN ({string.Join(", ", values.Select(v => $"'{v}'"))})";

    private static void Ck<T>(EntityTypeBuilder<T> e, string name, string sql) where T : class =>
        e.ToTable(t => t.HasCheckConstraint($"CK_{e.Metadata.GetTableName()}_{name}", sql));

    private static void Fk<TChild, TParent>(EntityTypeBuilder<TChild> e, Expression<Func<TChild, object?>> fk)
        where TChild : class where TParent : class =>
        e.HasOne<TParent>().WithMany().HasForeignKey(fk).OnDelete(DeleteBehavior.NoAction);

    private const string Now = "SYSUTCDATETIME()";

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // Mọi khóa ngoại: NO ACTION (không xóa cứng dữ liệu đã tham chiếu — NFR-D04).
        // Cột theo dõi CreatedBy/UpdatedBy → Users, CreatedAt mặc định SYSUTCDATETIME().
        foreach (var et in mb.Model.GetEntityTypes().Where(t => typeof(Auditable).IsAssignableFrom(t.ClrType)).ToList())
        {
            var e = mb.Entity(et.ClrType);
            e.Property(nameof(Auditable.CreatedAt)).HasDefaultValueSql(Now);
            e.HasOne(typeof(User)).WithMany().HasForeignKey(nameof(Auditable.CreatedBy)).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(typeof(User)).WithMany().HasForeignKey(nameof(Auditable.UpdatedBy)).OnDelete(DeleteBehavior.NoAction);
        }

        // ===== Nhóm A =====
        mb.Entity<Department>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            Fk<Department, Department>(e, x => x.ParentId);
        });

        mb.Entity<Position>(e => e.HasIndex(x => x.Code).IsUnique());

        mb.Entity<User>(e =>
        {
            e.HasIndex(x => x.EmployeeCode).IsUnique();
            e.HasIndex(x => x.Username).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Position).WithMany().HasForeignKey(x => x.PositionId).OnDelete(DeleteBehavior.NoAction);
            e.Property(x => x.Status).HasDefaultValue(UserStatus.Active);
            Ck(e, "Status", In("Status", UserStatus.All));
        });

        mb.Entity<UserRole>(e =>
        {
            e.HasKey(x => new { x.UserId, x.RoleCode });
            e.HasOne<User>().WithMany(u => u.Roles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
            Fk<UserRole, User>(e, x => x.GrantedBy);
            e.Property(x => x.GrantedAt).HasDefaultValueSql(Now);
            Ck(e, "RoleCode", In("RoleCode", RoleCodes.All));
        });

        mb.Entity<Notification>(e =>
        {
            Fk<Notification, User>(e, x => x.UserId);
            e.Property(x => x.CreatedAt).HasDefaultValueSql(Now);
            e.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt }).IsDescending(false, false, true);
        });

        mb.Entity<AuditLog>(e =>
        {
            Fk<AuditLog, User>(e, x => x.UserId);
            e.Property(x => x.CreatedAt).HasDefaultValueSql(Now);
            e.HasIndex(x => new { x.EntityType, x.EntityId, x.CreatedAt });
            e.HasIndex(x => new { x.UserId, x.CreatedAt });
            Ck(e, "DataJson", "[DataJson] IS NULL OR ISJSON([DataJson]) = 1");
        });

        // ===== Nhóm B =====
        mb.Entity<Category>(e =>
        {
            Fk<Category, Category>(e, x => x.ParentId);
            e.HasIndex(x => new { x.CategoryType, x.ParentId, x.Name }).IsUnique();
            Ck(e, "CategoryType", In("CategoryType", CategoryTypes.All));
        });

        mb.Entity<Course>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            Fk<Course, Category>(e, x => x.CategoryId);
            e.Property(x => x.Status).HasDefaultValue(CourseStatus.Active);
            e.Property(x => x.ForumEnabled).HasDefaultValue(true);
            Ck(e, "DeliveryMode", In("DeliveryMode", DeliveryModes.All));
            Ck(e, "Status", In("Status", CourseStatus.All));
        });

        mb.Entity<CourseVersion>(e =>
        {
            e.HasOne(x => x.Course).WithMany(c => c.Versions).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.CourseId, x.VersionNo }).IsUnique();
            // Mỗi khóa tối đa một phiên bản đang xuất bản (FR02-09)
            e.HasIndex(x => x.CourseId).IsUnique().HasFilter("[Status] = 'PUBLISHED'").HasDatabaseName("UX_CourseVersions_OnePublished");
            e.Property(x => x.Status).HasDefaultValue(VersionStatus.Draft);
            Ck(e, "Status", In("Status", VersionStatus.All));
            Ck(e, "DefaultCompletionDays", "[DefaultCompletionDays] IS NULL OR [DefaultCompletionDays] > 0");
        });

        mb.Entity<Module>(e =>
        {
            e.HasOne<CourseVersion>().WithMany(v => v.Modules).HasForeignKey(x => x.CourseVersionId).OnDelete(DeleteBehavior.NoAction);
        });

        mb.Entity<LearningActivity>(e =>
        {
            e.HasKey(x => x.ActivityId);
            e.HasOne<Module>().WithMany(m => m.Activities).HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.NoAction);
            Fk<LearningActivity, CourseVersion>(e, x => x.CourseVersionId);
            Fk<LearningActivity, LearningActivity>(e, x => x.PrerequisiteActivityId);
            Fk<LearningActivity, DocumentVersion>(e, x => x.DocumentVersionId);
            e.Property(x => x.IsRequired).HasDefaultValue(true);
            e.Property(x => x.RequireAttendance).HasDefaultValue(true);
            Ck(e, "ActivityType", In("ActivityType", ActivityTypes.All));
            Ck(e, "MinWatchPercent", "[MinWatchPercent] IS NULL OR [MinWatchPercent] BETWEEN 1 AND 100");
            Ck(e, "PassScore", "[PassScore] IS NULL OR [PassScore] BETWEEN 0 AND 100");
            Ck(e, "Prerequisite", "[PrerequisiteActivityId] IS NULL OR [PrerequisiteActivityId] <> [ActivityId]");
            // C-03: cột cấu hình theo loại hoạt động
            Ck(e, "TypeConfig",
                "([ActivityType] IN ('VIDEO','DOCUMENT') AND (([ContentPath] IS NULL AND [DocumentVersionId] IS NOT NULL) OR ([ContentPath] IS NOT NULL AND [DocumentVersionId] IS NULL))"
                + " AND [Instructions] IS NULL AND [PassScore] IS NULL AND [TimeLimitMinutes] IS NULL AND [MaxAttempts] IS NULL)"
                + " OR ([ActivityType] = 'QUIZ' AND [PassScore] IS NOT NULL AND [ContentPath] IS NULL AND [DocumentVersionId] IS NULL AND [Instructions] IS NULL)"
                + " OR ([ActivityType] = 'ASSIGNMENT' AND [Instructions] IS NOT NULL AND [PassScore] IS NOT NULL AND [ContentPath] IS NULL AND [DocumentVersionId] IS NULL AND [TimeLimitMinutes] IS NULL AND [MaxAttempts] IS NULL)"
                + " OR ([ActivityType] = 'SESSION' AND [ContentPath] IS NULL AND [DocumentVersionId] IS NULL AND [Instructions] IS NULL AND [PassScore] IS NULL AND [TimeLimitMinutes] IS NULL AND [MaxAttempts] IS NULL)");
        });

        mb.Entity<Question>(e =>
        {
            Fk<Question, LearningActivity>(e, x => x.ActivityId);
            Ck(e, "QuestionType", In("QuestionType", QuestionTypes.All));
            Ck(e, "OptionsJson", "ISJSON([OptionsJson]) = 1");
        });

        mb.Entity<InstructorAssignment>(e =>
        {
            Fk<InstructorAssignment, User>(e, x => x.UserId);
            Fk<InstructorAssignment, Course>(e, x => x.CourseId);
            Fk<InstructorAssignment, Class>(e, x => x.ClassId);
            Fk<InstructorAssignment, User>(e, x => x.AssignedBy);
            e.Property(x => x.AssignedAt).HasDefaultValueSql(Now);
            Ck(e, "Scope", "([CourseId] IS NOT NULL AND [ClassId] IS NULL) OR ([CourseId] IS NULL AND [ClassId] IS NOT NULL)");
            e.HasIndex(x => new { x.UserId, x.CourseId }).IsUnique().HasFilter("[CourseId] IS NOT NULL");
            e.HasIndex(x => new { x.UserId, x.ClassId }).IsUnique().HasFilter("[ClassId] IS NOT NULL");
            e.HasIndex(x => x.CourseId).IsUnique().HasFilter("[IsPrimary] = 1 AND [CourseId] IS NOT NULL")
                .HasDatabaseName("UX_InstructorAssignments_OnePrimary");
        });

        // ===== Nhóm C =====
        mb.Entity<Document>(e =>
        {
            Fk<Document, Category>(e, x => x.CategoryId);
            Fk<Document, DocumentVersion>(e, x => x.CurrentVersionId);
            e.Property(x => x.Visibility).HasDefaultValue(Domain.Visibility.All_);
            e.Property(x => x.Status).HasDefaultValue(DocumentStatus.Draft);
            Ck(e, "Visibility", In("Visibility", Domain.Visibility.All));
            Ck(e, "Status", In("Status", DocumentStatus.All));
        });

        mb.Entity<DocumentVersion>(e =>
        {
            Fk<DocumentVersion, Document>(e, x => x.DocumentId);
            Fk<DocumentVersion, User>(e, x => x.UploadedBy);
            e.HasIndex(x => new { x.DocumentId, x.VersionNo }).IsUnique();
            e.Property(x => x.Status).HasDefaultValue(DocumentVersionStatus.Draft);
            e.Property(x => x.UploadedAt).HasDefaultValueSql(Now);
            Ck(e, "Status", In("Status", DocumentVersionStatus.All));
            Ck(e, "FileSizeBytes", "[FileSizeBytes] > 0");
        });

        mb.Entity<DocumentAccess>(e =>
        {
            e.ToTable("DocumentAccess");
            Fk<DocumentAccess, Document>(e, x => x.DocumentId);
            Fk<DocumentAccess, Department>(e, x => x.DepartmentId);
            Ck(e, "Target", "([DepartmentId] IS NOT NULL AND [RoleCode] IS NULL) OR ([DepartmentId] IS NULL AND [RoleCode] IS NOT NULL)");
            Ck(e, "RoleCode", "[RoleCode] IS NULL OR " + In("RoleCode", RoleCodes.All));
            e.HasIndex(x => new { x.DocumentId, x.DepartmentId }).IsUnique().HasFilter("[DepartmentId] IS NOT NULL");
            e.HasIndex(x => new { x.DocumentId, x.RoleCode }).IsUnique().HasFilter("[RoleCode] IS NOT NULL");
        });

        // ===== Nhóm D =====
        mb.Entity<LearningPath>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Status).HasDefaultValue(PathStatus.Draft);
            Ck(e, "Status", In("Status", PathStatus.All));
            Ck(e, "DefaultDurationDays", "[DefaultDurationDays] IS NULL OR [DefaultDurationDays] > 0");
        });

        mb.Entity<LearningPathCourse>(e =>
        {
            e.HasKey(x => new { x.LearningPathId, x.CourseId });
            Fk<LearningPathCourse, LearningPath>(e, x => x.LearningPathId);
            Fk<LearningPathCourse, Course>(e, x => x.CourseId);
            e.Property(x => x.IsRequired).HasDefaultValue(true);
            e.Property(x => x.AcceptPriorResult).HasDefaultValue(true);
            Ck(e, "Prerequisite", "[PrerequisiteCourseId] IS NULL OR [PrerequisiteCourseId] <> [CourseId]");
        });

        mb.Entity<TrainingAssignment>(e =>
        {
            Fk<TrainingAssignment, CourseVersion>(e, x => x.CourseVersionId);
            Fk<TrainingAssignment, Class>(e, x => x.ClassId);
            Fk<TrainingAssignment, LearningPath>(e, x => x.LearningPathId);
            e.Property(x => x.Status).HasDefaultValue(AssignmentStatus.Active);
            e.HasIndex(x => x.BatchId);
            Ck(e, "Mode", In("Mode", AssignmentModes.All));
            Ck(e, "TargetType", In("TargetType", TargetTypes.All));
            Ck(e, "Status", In("Status", AssignmentStatus.All));
            // C-04
            Ck(e, "OneContent",
                "(CASE WHEN [CourseVersionId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [ClassId] IS NULL THEN 0 ELSE 1 END"
                + " + CASE WHEN [LearningPathId] IS NULL THEN 0 ELSE 1 END) = 1");
            Ck(e, "Target", "([TargetType] = 'ALL' AND [TargetId] IS NULL) OR ([TargetType] <> 'ALL' AND [TargetId] IS NOT NULL)");
            Ck(e, "ModeAssign", "[Mode] <> 'ASSIGN' OR ([TargetType] = 'USER' AND [OpenFrom] IS NULL AND [OpenUntil] IS NULL)");
            Ck(e, "ModeOpen", "[Mode] <> 'OPEN' OR ([LearningPathId] IS NULL AND [DueDate] IS NULL)");
            Ck(e, "OpenWindow", "[OpenFrom] IS NULL OR [OpenUntil] IS NULL OR [OpenUntil] > [OpenFrom]");
            e.HasIndex(x => new { x.TargetId, x.LearningPathId }).IsUnique()
                .HasFilter("[Mode] = 'ASSIGN' AND [Status] = 'ACTIVE' AND [LearningPathId] IS NOT NULL")
                .HasDatabaseName("UX_TrainingAssignments_OneActivePathPerUser");
        });

        mb.Entity<Class>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            Fk<Class, CourseVersion>(e, x => x.CourseVersionId);
            Fk<Class, Course>(e, x => x.CourseId);
            e.Property(x => x.Status).HasDefaultValue(ClassStatus.Draft);
            Ck(e, "Status", In("Status", ClassStatus.All));
            Ck(e, "Dates", "[EndDate] >= [StartDate]");
            Ck(e, "Capacity", "[Capacity] IS NULL OR [Capacity] > 0");
            Ck(e, "EnrolledCount", "[EnrolledCount] >= 0 AND ([Capacity] IS NULL OR [EnrolledCount] <= [Capacity])");
        });

        mb.Entity<ClassSession>(e =>
        {
            e.HasKey(x => x.SessionId);
            Fk<ClassSession, Class>(e, x => x.ClassId);
            Fk<ClassSession, LearningActivity>(e, x => x.ActivityId);
            Fk<ClassSession, User>(e, x => x.InstructorId);
            e.Property(x => x.Status).HasDefaultValue(SessionStatus.Planned);
            Ck(e, "Status", In("Status", SessionStatus.All));
            Ck(e, "Time", "[EndTime] > [StartTime]");
            e.HasIndex(x => new { x.ClassId, x.StartTime });
        });

        mb.Entity<Enrollment>(e =>
        {
            Fk<Enrollment, User>(e, x => x.UserId);
            Fk<Enrollment, Course>(e, x => x.CourseId);
            Fk<Enrollment, CourseVersion>(e, x => x.CourseVersionId);
            Fk<Enrollment, Class>(e, x => x.ClassId);
            Fk<Enrollment, TrainingAssignment>(e, x => x.TrainingAssignmentId);
            Fk<Enrollment, User>(e, x => x.FinalizedBy);
            e.Property(x => x.EnrolledAt).HasDefaultValueSql(Now);
            e.Property(x => x.Status).HasDefaultValue(EnrollmentStatus.NotStarted);
            Ck(e, "Source", In("Source", EnrollmentSources.All));
            Ck(e, "Status", In("Status", EnrollmentStatus.All));
            Ck(e, "Result", "[Result] IS NULL OR " + In("Result", EnrollmentResults.All));
            Ck(e, "ProgressPercent", "[ProgressPercent] BETWEEN 0 AND 100");
            Ck(e, "SourceAssignment",
                "([Source] = 'SELF' AND [TrainingAssignmentId] IS NULL) OR ([Source] = 'ASSIGNED' AND [TrainingAssignmentId] IS NOT NULL)");
            Ck(e, "Completed",
                "([Status] = 'COMPLETED' AND [Result] = 'PASSED' AND [CompletedAt] IS NOT NULL)"
                + " OR ([Status] <> 'COMPLETED' AND ([Result] IS NULL OR [Result] <> 'PASSED'))");
            Ck(e, "Closed", "[Status] <> 'CLOSED' OR ([Result] = 'FAILED' AND [FinalizedAt] IS NOT NULL)");
            // BR-15: tối đa một ghi danh đang hiệu lực cho mỗi nhân viên + khóa đào tạo
            e.HasIndex(x => new { x.UserId, x.CourseId }).IsUnique()
                .HasFilter("[Status] IN ('NOT_STARTED', 'IN_PROGRESS')")
                .HasDatabaseName("UX_Enrollments_OneActivePerCourse");
            e.HasIndex(x => new { x.UserId, x.Status });
            e.HasIndex(x => new { x.CourseVersionId, x.Status });
            e.HasIndex(x => x.DueDate).HasFilter("[Status] IN ('NOT_STARTED', 'IN_PROGRESS')");
        });

        // ===== Nhóm E =====
        mb.Entity<ActivityProgress>(e =>
        {
            e.ToTable("ActivityProgress");
            e.HasKey(x => new { x.EnrollmentId, x.ActivityId });
            e.Property(x => x.Status).HasDefaultValue(ProgressStatus.NotStarted);
            Ck(e, "Status", In("Status", ProgressStatus.All));
        });

        mb.Entity<QuizAttempt>(e =>
        {
            e.HasIndex(x => new { x.EnrollmentId, x.ActivityId, x.AttemptNo }).IsUnique();
            e.Property(x => x.StartedAt).HasDefaultValueSql(Now);
            e.Property(x => x.Status).HasDefaultValue(AttemptStatus.InProgress);
            Ck(e, "Status", In("Status", AttemptStatus.All));
            Ck(e, "AnswersJson", "[AnswersJson] IS NULL OR ISJSON([AnswersJson]) = 1");
            Ck(e, "Score", "[Score] IS NULL OR [Score] BETWEEN 0 AND 100");
        });

        mb.Entity<AssignmentSubmission>(e =>
        {
            e.HasKey(x => x.SubmissionId);
            e.HasIndex(x => new { x.EnrollmentId, x.ActivityId, x.SubmissionNo }).IsUnique();
            Fk<AssignmentSubmission, User>(e, x => x.GradedBy);
            e.Property(x => x.SubmittedAt).HasDefaultValueSql(Now);
            e.Property(x => x.Status).HasDefaultValue(SubmissionStatus.Submitted);
            Ck(e, "Status", In("Status", SubmissionStatus.All));
            Ck(e, "Score", "[Score] IS NULL OR [Score] BETWEEN 0 AND 100");
            Ck(e, "Graded",
                "([Status] = 'GRADED' AND [Score] IS NOT NULL AND [GradedBy] IS NOT NULL AND [GradedAt] IS NOT NULL)"
                + " OR ([Status] = 'SUBMITTED' AND [Score] IS NULL AND [GradedBy] IS NULL AND [GradedAt] IS NULL)");
        });

        mb.Entity<Attendance>(e =>
        {
            e.HasKey(x => new { x.SessionId, x.EnrollmentId });
            Fk<Attendance, User>(e, x => x.RecordedBy);
            e.Property(x => x.RecordedAt).HasDefaultValueSql(Now);
            Ck(e, "Status", In("Status", AttendanceStatus.All));
            Ck(e, "ExcusedReason", "[Status] <> 'EXCUSED' OR ([Note] IS NOT NULL AND LEN([Note]) > 0)");
        });

        // ===== Nhóm F =====
        mb.Entity<ForumPost>(e =>
        {
            e.HasKey(x => x.PostId);
            Fk<ForumPost, Course>(e, x => x.CourseId);
            Fk<ForumPost, Class>(e, x => x.ClassId);
            Fk<ForumPost, ForumPost>(e, x => x.ParentPostId);
            Fk<ForumPost, ForumPost>(e, x => x.AcceptedReplyId);
            // C-06
            Ck(e, "Topic", "[ParentPostId] IS NOT NULL OR [Title] IS NOT NULL");
            Ck(e, "Reply", "[ParentPostId] IS NULL OR ([IsPinned] = 0 AND [AcceptedReplyId] IS NULL)");
            e.HasIndex(x => new { x.CourseId, x.ClassId, x.ParentPostId, x.CreatedAt }).IsDescending(false, false, false, true);
        });
    }
}
