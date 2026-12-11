using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BravoLms.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActivityProgress",
                columns: table => new
                {
                    EnrollmentId = table.Column<int>(type: "int", nullable: false),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    CourseVersionId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "NOT_STARTED"),
                    WatchedSeconds = table.Column<int>(type: "int", nullable: true),
                    LastPositionSec = table.Column<int>(type: "int", nullable: true),
                    ReadConfirmedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    BestScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    LastAccessAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityProgress", x => new { x.EnrollmentId, x.ActivityId });
                    table.CheckConstraint("CK_ActivityProgress_Status", "[Status] IN ('NOT_STARTED', 'IN_PROGRESS', 'COMPLETED')");
                });

            migrationBuilder.CreateTable(
                name: "QuizAttempts",
                columns: table => new
                {
                    QuizAttemptId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EnrollmentId = table.Column<int>(type: "int", nullable: false),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    CourseVersionId = table.Column<int>(type: "int", nullable: false),
                    AttemptNo = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    AnswersJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Score = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "IN_PROGRESS")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuizAttempts", x => x.QuizAttemptId);
                    table.CheckConstraint("CK_QuizAttempts_AnswersJson", "[AnswersJson] IS NULL OR ISJSON([AnswersJson]) = 1");
                    table.CheckConstraint("CK_QuizAttempts_Score", "[Score] IS NULL OR [Score] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_QuizAttempts_Status", "[Status] IN ('IN_PROGRESS', 'SUBMITTED', 'EXPIRED')");
                });

            migrationBuilder.CreateTable(
                name: "AssignmentSubmissions",
                columns: table => new
                {
                    SubmissionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EnrollmentId = table.Column<int>(type: "int", nullable: false),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    CourseVersionId = table.Column<int>(type: "int", nullable: false),
                    SubmissionNo = table.Column<int>(type: "int", nullable: false),
                    FilePath = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "SUBMITTED"),
                    Score = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    Feedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    GradedBy = table.Column<int>(type: "int", nullable: true),
                    GradedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentSubmissions", x => x.SubmissionId);
                    table.CheckConstraint("CK_AssignmentSubmissions_Graded", "([Status] = 'GRADED' AND [Score] IS NOT NULL AND [GradedBy] IS NOT NULL AND [GradedAt] IS NOT NULL) OR ([Status] = 'SUBMITTED' AND [Score] IS NULL AND [GradedBy] IS NULL AND [GradedAt] IS NULL)");
                    table.CheckConstraint("CK_AssignmentSubmissions_Score", "[Score] IS NULL OR [Score] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_AssignmentSubmissions_Status", "[Status] IN ('SUBMITTED', 'GRADED')");
                });

            migrationBuilder.CreateTable(
                name: "Attendances",
                columns: table => new
                {
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    EnrollmentId = table.Column<int>(type: "int", nullable: false),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedBy = table.Column<int>(type: "int", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attendances", x => new { x.SessionId, x.EnrollmentId });
                    table.CheckConstraint("CK_Attendances_Status", "[Status] IN ('PRESENT', 'LATE', 'ABSENT', 'EXCUSED')");
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    AuditLogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    Action = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    EntityType = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    EntityId = table.Column<long>(type: "bigint", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IpAddress = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.AuditLogId);
                    table.CheckConstraint("CK_AuditLogs_DataJson", "[DataJson] IS NULL OR ISJSON([DataJson]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryType = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    ParentId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.CategoryId);
                    table.CheckConstraint("CK_Categories_CategoryType", "[CategoryType] IN ('COURSE', 'DOCUMENT')");
                    table.ForeignKey(
                        name: "FK_Categories_Categories_ParentId",
                        column: x => x.ParentId,
                        principalTable: "Categories",
                        principalColumn: "CategoryId");
                });

            migrationBuilder.CreateTable(
                name: "Classes",
                columns: table => new
                {
                    ClassId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseVersionId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: true),
                    EnrolledCount = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "DRAFT"),
                    ForumEnabled = table.Column<bool>(type: "bit", nullable: false),
                    ForumReadOnly = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Classes", x => x.ClassId);
                    table.CheckConstraint("CK_Classes_Capacity", "[Capacity] IS NULL OR [Capacity] > 0");
                    table.CheckConstraint("CK_Classes_Dates", "[EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_Classes_EnrolledCount", "[EnrolledCount] >= 0 AND ([Capacity] IS NULL OR [EnrolledCount] <= [Capacity])");
                    table.CheckConstraint("CK_Classes_Status", "[Status] IN ('DRAFT', 'SCHEDULED', 'IN_PROGRESS', 'COMPLETED', 'CANCELLED')");
                });

            migrationBuilder.CreateTable(
                name: "ClassSessions",
                columns: table => new
                {
                    SessionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    CourseVersionId = table.Column<int>(type: "int", nullable: false),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    InstructorId = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    EndTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    MeetingUrl = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    Preparation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "PLANNED"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassSessions", x => x.SessionId);
                    table.CheckConstraint("CK_ClassSessions_Status", "[Status] IN ('PLANNED', 'DONE', 'CANCELLED')");
                    table.CheckConstraint("CK_ClassSessions_Time", "[EndTime] > [StartTime]");
                    table.ForeignKey(
                        name: "FK_ClassSessions_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "ClassId");
                });

            migrationBuilder.CreateTable(
                name: "Courses",
                columns: table => new
                {
                    CourseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    DeliveryMode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Objectives = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TargetAudience = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ThumbnailPath = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "ACTIVE"),
                    ForumEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ForumReadOnly = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Courses", x => x.CourseId);
                    table.CheckConstraint("CK_Courses_DeliveryMode", "[DeliveryMode] IN ('SELF_PACED', 'BLENDED')");
                    table.CheckConstraint("CK_Courses_Status", "[Status] IN ('ACTIVE', 'ARCHIVED')");
                    table.ForeignKey(
                        name: "FK_Courses_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "CategoryId");
                });

            migrationBuilder.CreateTable(
                name: "CourseVersions",
                columns: table => new
                {
                    CourseVersionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    EstimatedHours = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    DefaultCompletionDays = table.Column<int>(type: "int", nullable: true),
                    ChangeNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "DRAFT"),
                    ReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseVersions", x => x.CourseVersionId);
                    table.CheckConstraint("CK_CourseVersions_DefaultCompletionDays", "[DefaultCompletionDays] IS NULL OR [DefaultCompletionDays] > 0");
                    table.CheckConstraint("CK_CourseVersions_Status", "[Status] IN ('DRAFT', 'PENDING', 'PUBLISHED', 'ARCHIVED')");
                    table.ForeignKey(
                        name: "FK_CourseVersions_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                });

            migrationBuilder.CreateTable(
                name: "Departments",
                columns: table => new
                {
                    DepartmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ParentId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.DepartmentId);
                    table.ForeignKey(
                        name: "FK_Departments_Departments_ParentId",
                        column: x => x.ParentId,
                        principalTable: "Departments",
                        principalColumn: "DepartmentId");
                });

            migrationBuilder.CreateTable(
                name: "DocumentAccess",
                columns: table => new
                {
                    DocumentAccessId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    RoleCode = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentAccess", x => x.DocumentAccessId);
                    table.CheckConstraint("CK_DocumentAccess_RoleCode", "[RoleCode] IS NULL OR [RoleCode] IN ('EMP', 'INS', 'TM', 'ADM')");
                    table.CheckConstraint("CK_DocumentAccess_Target", "([DepartmentId] IS NOT NULL AND [RoleCode] IS NULL) OR ([DepartmentId] IS NULL AND [RoleCode] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_DocumentAccess_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "DepartmentId");
                });

            migrationBuilder.CreateTable(
                name: "Documents",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Keywords = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Visibility = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "ALL"),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "DRAFT"),
                    CurrentVersionId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documents", x => x.DocumentId);
                    table.CheckConstraint("CK_Documents_Status", "[Status] IN ('DRAFT', 'PENDING', 'PUBLISHED', 'UNPUBLISHED')");
                    table.CheckConstraint("CK_Documents_Visibility", "[Visibility] IN ('ALL', 'RESTRICTED')");
                    table.ForeignKey(
                        name: "FK_Documents_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "CategoryId");
                });

            migrationBuilder.CreateTable(
                name: "DocumentVersions",
                columns: table => new
                {
                    DocumentVersionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    FilePath = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    MimeType = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    ChangeNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "DRAFT"),
                    ReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UploadedBy = table.Column<int>(type: "int", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentVersions", x => x.DocumentVersionId);
                    table.CheckConstraint("CK_DocumentVersions_FileSizeBytes", "[FileSizeBytes] > 0");
                    table.CheckConstraint("CK_DocumentVersions_Status", "[Status] IN ('DRAFT', 'PENDING', 'APPROVED', 'REJECTED')");
                    table.ForeignKey(
                        name: "FK_DocumentVersions_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "DocumentId");
                });

            migrationBuilder.CreateTable(
                name: "Enrollments",
                columns: table => new
                {
                    EnrollmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    CourseVersionId = table.Column<int>(type: "int", nullable: false),
                    ClassId = table.Column<int>(type: "int", nullable: true),
                    TrainingAssignmentId = table.Column<int>(type: "int", nullable: true),
                    Source = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    EnrolledAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    StartedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "NOT_STARTED"),
                    ProgressPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Result = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    FinalScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    FinalizedBy = table.Column<int>(type: "int", nullable: true),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enrollments", x => x.EnrollmentId);
                    table.CheckConstraint("CK_Enrollments_Closed", "[Status] <> 'CLOSED' OR ([Result] = 'FAILED' AND [FinalizedBy] IS NOT NULL AND [FinalizedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_Enrollments_Completed", "([Status] = 'COMPLETED' AND [Result] = 'PASSED' AND [CompletedAt] IS NOT NULL) OR ([Status] <> 'COMPLETED' AND ([Result] IS NULL OR [Result] <> 'PASSED'))");
                    table.CheckConstraint("CK_Enrollments_ProgressPercent", "[ProgressPercent] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_Enrollments_Result", "[Result] IS NULL OR [Result] IN ('PASSED', 'FAILED')");
                    table.CheckConstraint("CK_Enrollments_Source", "[Source] IN ('ASSIGNED', 'SELF')");
                    table.CheckConstraint("CK_Enrollments_SourceAssignment", "([Source] = 'SELF' AND [TrainingAssignmentId] IS NULL) OR ([Source] = 'ASSIGNED' AND [TrainingAssignmentId] IS NOT NULL)");
                    table.CheckConstraint("CK_Enrollments_Status", "[Status] IN ('NOT_STARTED', 'IN_PROGRESS', 'COMPLETED', 'CLOSED', 'WITHDRAWN', 'CANCELLED')");
                    table.ForeignKey(
                        name: "FK_Enrollments_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "ClassId");
                    table.ForeignKey(
                        name: "FK_Enrollments_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalTable: "CourseVersions",
                        principalColumn: "CourseVersionId");
                    table.ForeignKey(
                        name: "FK_Enrollments_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                });

            migrationBuilder.CreateTable(
                name: "ForumPosts",
                columns: table => new
                {
                    PostId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    ClassId = table.Column<int>(type: "int", nullable: true),
                    ParentPostId = table.Column<int>(type: "int", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AttachmentPath = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    AttachmentName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    IsPinned = table.Column<bool>(type: "bit", nullable: false),
                    IsHidden = table.Column<bool>(type: "bit", nullable: false),
                    AcceptedReplyId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ForumPosts", x => x.PostId);
                    table.CheckConstraint("CK_ForumPosts_Reply", "[ParentPostId] IS NULL OR ([IsPinned] = 0 AND [AcceptedReplyId] IS NULL)");
                    table.CheckConstraint("CK_ForumPosts_Topic", "[ParentPostId] IS NOT NULL OR [Title] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ForumPosts_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "ClassId");
                    table.ForeignKey(
                        name: "FK_ForumPosts_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                    table.ForeignKey(
                        name: "FK_ForumPosts_ForumPosts_AcceptedReplyId",
                        column: x => x.AcceptedReplyId,
                        principalTable: "ForumPosts",
                        principalColumn: "PostId");
                    table.ForeignKey(
                        name: "FK_ForumPosts_ForumPosts_ParentPostId",
                        column: x => x.ParentPostId,
                        principalTable: "ForumPosts",
                        principalColumn: "PostId");
                });

            migrationBuilder.CreateTable(
                name: "InstructorAssignments",
                columns: table => new
                {
                    InstructorAssignmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: true),
                    ClassId = table.Column<int>(type: "int", nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    AssignedBy = table.Column<int>(type: "int", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorAssignments", x => x.InstructorAssignmentId);
                    table.CheckConstraint("CK_InstructorAssignments_Scope", "([CourseId] IS NOT NULL AND [ClassId] IS NULL) OR ([CourseId] IS NULL AND [ClassId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_InstructorAssignments_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "ClassId");
                    table.ForeignKey(
                        name: "FK_InstructorAssignments_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                });

            migrationBuilder.CreateTable(
                name: "LearningActivities",
                columns: table => new
                {
                    ActivityId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ModuleId = table.Column<int>(type: "int", nullable: false),
                    CourseVersionId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActivityType = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    EstimatedMinutes = table.Column<int>(type: "int", nullable: true),
                    PrerequisiteActivityId = table.Column<int>(type: "int", nullable: true),
                    ContentPath = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    DocumentVersionId = table.Column<int>(type: "int", nullable: true),
                    VideoDurationSec = table.Column<int>(type: "int", nullable: true),
                    MinWatchPercent = table.Column<byte>(type: "tinyint", nullable: true),
                    RequireReadConfirm = table.Column<bool>(type: "bit", nullable: false),
                    TimeLimitMinutes = table.Column<int>(type: "int", nullable: true),
                    MaxAttempts = table.Column<int>(type: "int", nullable: true),
                    Instructions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DueOffsetDays = table.Column<int>(type: "int", nullable: true),
                    AllowResubmit = table.Column<bool>(type: "bit", nullable: false),
                    PassScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    RequireAttendance = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningActivities", x => x.ActivityId);
                    table.CheckConstraint("CK_LearningActivities_ActivityType", "[ActivityType] IN ('VIDEO', 'DOCUMENT', 'QUIZ', 'ASSIGNMENT', 'SESSION')");
                    table.CheckConstraint("CK_LearningActivities_MinWatchPercent", "[MinWatchPercent] IS NULL OR [MinWatchPercent] BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_LearningActivities_PassScore", "[PassScore] IS NULL OR [PassScore] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_LearningActivities_Prerequisite", "[PrerequisiteActivityId] IS NULL OR [PrerequisiteActivityId] <> [ActivityId]");
                    table.CheckConstraint("CK_LearningActivities_TypeConfig", "([ActivityType] IN ('VIDEO','DOCUMENT') AND (([ContentPath] IS NULL AND [DocumentVersionId] IS NOT NULL) OR ([ContentPath] IS NOT NULL AND [DocumentVersionId] IS NULL)) AND [Instructions] IS NULL AND [PassScore] IS NULL AND [TimeLimitMinutes] IS NULL AND [MaxAttempts] IS NULL) OR ([ActivityType] = 'QUIZ' AND [PassScore] IS NOT NULL AND [ContentPath] IS NULL AND [DocumentVersionId] IS NULL AND [Instructions] IS NULL) OR ([ActivityType] = 'ASSIGNMENT' AND [Instructions] IS NOT NULL AND [PassScore] IS NOT NULL AND [ContentPath] IS NULL AND [DocumentVersionId] IS NULL AND [TimeLimitMinutes] IS NULL AND [MaxAttempts] IS NULL) OR ([ActivityType] = 'SESSION' AND [ContentPath] IS NULL AND [DocumentVersionId] IS NULL AND [Instructions] IS NULL AND [PassScore] IS NULL AND [TimeLimitMinutes] IS NULL AND [MaxAttempts] IS NULL)");
                    table.ForeignKey(
                        name: "FK_LearningActivities_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalTable: "CourseVersions",
                        principalColumn: "CourseVersionId");
                    table.ForeignKey(
                        name: "FK_LearningActivities_DocumentVersions_DocumentVersionId",
                        column: x => x.DocumentVersionId,
                        principalTable: "DocumentVersions",
                        principalColumn: "DocumentVersionId");
                    table.ForeignKey(
                        name: "FK_LearningActivities_LearningActivities_PrerequisiteActivityId",
                        column: x => x.PrerequisiteActivityId,
                        principalTable: "LearningActivities",
                        principalColumn: "ActivityId");
                });

            migrationBuilder.CreateTable(
                name: "LearningPathCourses",
                columns: table => new
                {
                    LearningPathId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    PrerequisiteCourseId = table.Column<int>(type: "int", nullable: true),
                    AcceptPriorResult = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningPathCourses", x => new { x.LearningPathId, x.CourseId });
                    table.CheckConstraint("CK_LearningPathCourses_Prerequisite", "[PrerequisiteCourseId] IS NULL OR [PrerequisiteCourseId] <> [CourseId]");
                    table.ForeignKey(
                        name: "FK_LearningPathCourses_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "CourseId");
                });

            migrationBuilder.CreateTable(
                name: "LearningPaths",
                columns: table => new
                {
                    LearningPathId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DefaultDurationDays = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "DRAFT"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningPaths", x => x.LearningPathId);
                    table.CheckConstraint("CK_LearningPaths_DefaultDurationDays", "[DefaultDurationDays] IS NULL OR [DefaultDurationDays] > 0");
                    table.CheckConstraint("CK_LearningPaths_Status", "[Status] IN ('DRAFT', 'ACTIVE', 'ARCHIVED')");
                });

            migrationBuilder.CreateTable(
                name: "Modules",
                columns: table => new
                {
                    ModuleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseVersionId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Modules", x => x.ModuleId);
                    table.ForeignKey(
                        name: "FK_Modules_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalTable: "CourseVersions",
                        principalColumn: "CourseVersionId");
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    NotificationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RefType = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    RefId = table.Column<int>(type: "int", nullable: true),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    ReadAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.NotificationId);
                });

            migrationBuilder.CreateTable(
                name: "Positions",
                columns: table => new
                {
                    PositionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Positions", x => x.PositionId);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Username = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    PasswordHash = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    PositionId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "ACTIVE"),
                    FailedLoginCount = table.Column<int>(type: "int", nullable: false),
                    LockoutUntil = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    PasswordChangedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                    table.CheckConstraint("CK_Users_Status", "[Status] IN ('ACTIVE', 'LOCKED')");
                    table.ForeignKey(
                        name: "FK_Users_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "DepartmentId");
                    table.ForeignKey(
                        name: "FK_Users_Positions_PositionId",
                        column: x => x.PositionId,
                        principalTable: "Positions",
                        principalColumn: "PositionId");
                    table.ForeignKey(
                        name: "FK_Users_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_Users_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Questions",
                columns: table => new
                {
                    QuestionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    QuestionType = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OptionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Questions", x => x.QuestionId);
                    table.CheckConstraint("CK_Questions_OptionsJson", "ISJSON([OptionsJson]) = 1");
                    table.CheckConstraint("CK_Questions_QuestionType", "[QuestionType] IN ('SINGLE', 'MULTIPLE', 'TRUE_FALSE')");
                    table.ForeignKey(
                        name: "FK_Questions_LearningActivities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "LearningActivities",
                        principalColumn: "ActivityId");
                    table.ForeignKey(
                        name: "FK_Questions_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_Questions_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "TrainingAssignments",
                columns: table => new
                {
                    TrainingAssignmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Mode = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    CourseVersionId = table.Column<int>(type: "int", nullable: true),
                    ClassId = table.Column<int>(type: "int", nullable: true),
                    LearningPathId = table.Column<int>(type: "int", nullable: true),
                    TargetType = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    TargetId = table.Column<int>(type: "int", nullable: true),
                    TargetLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    OpenFrom = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    OpenUntil = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "ACTIVE"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrainingAssignments", x => x.TrainingAssignmentId);
                    table.CheckConstraint("CK_TrainingAssignments_Mode", "[Mode] IN ('ASSIGN', 'OPEN')");
                    table.CheckConstraint("CK_TrainingAssignments_ModeAssign", "[Mode] <> 'ASSIGN' OR ([TargetType] = 'USER' AND [OpenFrom] IS NULL AND [OpenUntil] IS NULL)");
                    table.CheckConstraint("CK_TrainingAssignments_ModeOpen", "[Mode] <> 'OPEN' OR ([LearningPathId] IS NULL AND [DueDate] IS NULL)");
                    table.CheckConstraint("CK_TrainingAssignments_OneContent", "(CASE WHEN [CourseVersionId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [ClassId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [LearningPathId] IS NULL THEN 0 ELSE 1 END) = 1");
                    table.CheckConstraint("CK_TrainingAssignments_OpenWindow", "[OpenFrom] IS NULL OR [OpenUntil] IS NULL OR [OpenUntil] > [OpenFrom]");
                    table.CheckConstraint("CK_TrainingAssignments_Status", "[Status] IN ('ACTIVE', 'CANCELLED')");
                    table.CheckConstraint("CK_TrainingAssignments_Target", "([TargetType] = 'ALL' AND [TargetId] IS NULL) OR ([TargetType] <> 'ALL' AND [TargetId] IS NOT NULL)");
                    table.CheckConstraint("CK_TrainingAssignments_TargetType", "[TargetType] IN ('ALL', 'DEPARTMENT', 'POSITION', 'USER')");
                    table.ForeignKey(
                        name: "FK_TrainingAssignments_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "ClassId");
                    table.ForeignKey(
                        name: "FK_TrainingAssignments_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalTable: "CourseVersions",
                        principalColumn: "CourseVersionId");
                    table.ForeignKey(
                        name: "FK_TrainingAssignments_LearningPaths_LearningPathId",
                        column: x => x.LearningPathId,
                        principalTable: "LearningPaths",
                        principalColumn: "LearningPathId");
                    table.ForeignKey(
                        name: "FK_TrainingAssignments_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_TrainingAssignments_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "UserRoles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RoleCode = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    GrantedBy = table.Column<int>(type: "int", nullable: true),
                    GrantedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleCode });
                    table.CheckConstraint("CK_UserRoles_RoleCode", "[RoleCode] IN ('EMP', 'INS', 'TM', 'ADM')");
                    table.ForeignKey(
                        name: "FK_UserRoles_Users_GrantedBy",
                        column: x => x.GrantedBy,
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_UserRoles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentSubmissions_EnrollmentId_ActivityId_SubmissionNo",
                table: "AssignmentSubmissions",
                columns: new[] { "EnrollmentId", "ActivityId", "SubmissionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentSubmissions_GradedBy",
                table: "AssignmentSubmissions",
                column: "GradedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_RecordedBy",
                table: "Attendances",
                column: "RecordedBy");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityType_EntityId_CreatedAt",
                table: "AuditLogs",
                columns: new[] { "EntityType", "EntityId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId_CreatedAt",
                table: "AuditLogs",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_CategoryType_ParentId_Name",
                table: "Categories",
                columns: new[] { "CategoryType", "ParentId", "Name" },
                unique: true,
                filter: "[ParentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_CreatedBy",
                table: "Categories",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_ParentId",
                table: "Categories",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_UpdatedBy",
                table: "Categories",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Classes_Code",
                table: "Classes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Classes_CourseId",
                table: "Classes",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Classes_CourseVersionId",
                table: "Classes",
                column: "CourseVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Classes_CreatedBy",
                table: "Classes",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Classes_UpdatedBy",
                table: "Classes",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ClassSessions_ActivityId",
                table: "ClassSessions",
                column: "ActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassSessions_ClassId_StartTime",
                table: "ClassSessions",
                columns: new[] { "ClassId", "StartTime" });

            migrationBuilder.CreateIndex(
                name: "IX_ClassSessions_CreatedBy",
                table: "ClassSessions",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ClassSessions_InstructorId",
                table: "ClassSessions",
                column: "InstructorId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassSessions_UpdatedBy",
                table: "ClassSessions",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CategoryId",
                table: "Courses",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_Code",
                table: "Courses",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CreatedBy",
                table: "Courses",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_UpdatedBy",
                table: "Courses",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_CourseVersions_CourseId_VersionNo",
                table: "CourseVersions",
                columns: new[] { "CourseId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseVersions_CreatedBy",
                table: "CourseVersions",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_CourseVersions_UpdatedBy",
                table: "CourseVersions",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "UX_CourseVersions_OnePublished",
                table: "CourseVersions",
                column: "CourseId",
                unique: true,
                filter: "[Status] = 'PUBLISHED'");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_Code",
                table: "Departments",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Departments_CreatedBy",
                table: "Departments",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_ParentId",
                table: "Departments",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_UpdatedBy",
                table: "Departments",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentAccess_DepartmentId",
                table: "DocumentAccess",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentAccess_DocumentId_DepartmentId",
                table: "DocumentAccess",
                columns: new[] { "DocumentId", "DepartmentId" },
                unique: true,
                filter: "[DepartmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentAccess_DocumentId_RoleCode",
                table: "DocumentAccess",
                columns: new[] { "DocumentId", "RoleCode" },
                unique: true,
                filter: "[RoleCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_CategoryId",
                table: "Documents",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_CreatedBy",
                table: "Documents",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_CurrentVersionId",
                table: "Documents",
                column: "CurrentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_UpdatedBy",
                table: "Documents",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentVersions_DocumentId_VersionNo",
                table: "DocumentVersions",
                columns: new[] { "DocumentId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentVersions_UploadedBy",
                table: "DocumentVersions",
                column: "UploadedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_ClassId",
                table: "Enrollments",
                column: "ClassId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_CourseId",
                table: "Enrollments",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_CourseVersionId_Status",
                table: "Enrollments",
                columns: new[] { "CourseVersionId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_CreatedBy",
                table: "Enrollments",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_DueDate",
                table: "Enrollments",
                column: "DueDate",
                filter: "[Status] IN ('NOT_STARTED', 'IN_PROGRESS')");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_FinalizedBy",
                table: "Enrollments",
                column: "FinalizedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_TrainingAssignmentId",
                table: "Enrollments",
                column: "TrainingAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_UpdatedBy",
                table: "Enrollments",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_UserId_Status",
                table: "Enrollments",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_Enrollments_OneActivePerCourse",
                table: "Enrollments",
                columns: new[] { "UserId", "CourseId" },
                unique: true,
                filter: "[Status] IN ('NOT_STARTED', 'IN_PROGRESS')");

            migrationBuilder.CreateIndex(
                name: "IX_ForumPosts_AcceptedReplyId",
                table: "ForumPosts",
                column: "AcceptedReplyId");

            migrationBuilder.CreateIndex(
                name: "IX_ForumPosts_ClassId",
                table: "ForumPosts",
                column: "ClassId");

            migrationBuilder.CreateIndex(
                name: "IX_ForumPosts_CourseId_ClassId_ParentPostId_CreatedAt",
                table: "ForumPosts",
                columns: new[] { "CourseId", "ClassId", "ParentPostId", "CreatedAt" },
                descending: new[] { false, false, false, true });

            migrationBuilder.CreateIndex(
                name: "IX_ForumPosts_CreatedBy",
                table: "ForumPosts",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ForumPosts_ParentPostId",
                table: "ForumPosts",
                column: "ParentPostId");

            migrationBuilder.CreateIndex(
                name: "IX_ForumPosts_UpdatedBy",
                table: "ForumPosts",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorAssignments_AssignedBy",
                table: "InstructorAssignments",
                column: "AssignedBy");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorAssignments_ClassId",
                table: "InstructorAssignments",
                column: "ClassId");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorAssignments_UserId_ClassId",
                table: "InstructorAssignments",
                columns: new[] { "UserId", "ClassId" },
                unique: true,
                filter: "[ClassId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorAssignments_UserId_CourseId",
                table: "InstructorAssignments",
                columns: new[] { "UserId", "CourseId" },
                unique: true,
                filter: "[CourseId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_InstructorAssignments_OnePrimary",
                table: "InstructorAssignments",
                column: "CourseId",
                unique: true,
                filter: "[IsPrimary] = 1 AND [CourseId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LearningActivities_CourseVersionId",
                table: "LearningActivities",
                column: "CourseVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningActivities_CreatedBy",
                table: "LearningActivities",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_LearningActivities_DocumentVersionId",
                table: "LearningActivities",
                column: "DocumentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningActivities_ModuleId",
                table: "LearningActivities",
                column: "ModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningActivities_PrerequisiteActivityId",
                table: "LearningActivities",
                column: "PrerequisiteActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningActivities_UpdatedBy",
                table: "LearningActivities",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_LearningPathCourses_CourseId",
                table: "LearningPathCourses",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningPaths_Code",
                table: "LearningPaths",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LearningPaths_CreatedBy",
                table: "LearningPaths",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_LearningPaths_UpdatedBy",
                table: "LearningPaths",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Modules_CourseVersionId",
                table: "Modules",
                column: "CourseVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Modules_CreatedBy",
                table: "Modules",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Modules_UpdatedBy",
                table: "Modules",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_IsRead_CreatedAt",
                table: "Notifications",
                columns: new[] { "UserId", "IsRead", "CreatedAt" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Positions_Code",
                table: "Positions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Positions_CreatedBy",
                table: "Positions",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Positions_UpdatedBy",
                table: "Positions",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_ActivityId",
                table: "Questions",
                column: "ActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_CreatedBy",
                table: "Questions",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_UpdatedBy",
                table: "Questions",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_QuizAttempts_EnrollmentId_ActivityId_AttemptNo",
                table: "QuizAttempts",
                columns: new[] { "EnrollmentId", "ActivityId", "AttemptNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAssignments_BatchId",
                table: "TrainingAssignments",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAssignments_ClassId",
                table: "TrainingAssignments",
                column: "ClassId");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAssignments_CourseVersionId",
                table: "TrainingAssignments",
                column: "CourseVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAssignments_CreatedBy",
                table: "TrainingAssignments",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAssignments_LearningPathId",
                table: "TrainingAssignments",
                column: "LearningPathId");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingAssignments_UpdatedBy",
                table: "TrainingAssignments",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "UX_TrainingAssignments_OneActivePathPerUser",
                table: "TrainingAssignments",
                columns: new[] { "TargetId", "LearningPathId" },
                unique: true,
                filter: "[Mode] = 'ASSIGN' AND [Status] = 'ACTIVE' AND [LearningPathId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_GrantedBy",
                table: "UserRoles",
                column: "GrantedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Users_CreatedBy",
                table: "Users",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Users_DepartmentId",
                table: "Users",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_EmployeeCode",
                table: "Users",
                column: "EmployeeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_PositionId",
                table: "Users",
                column: "PositionId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_UpdatedBy",
                table: "Users",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AssignmentSubmissions_Users_GradedBy",
                table: "AssignmentSubmissions",
                column: "GradedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Attendances_Users_RecordedBy",
                table: "Attendances",
                column: "RecordedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_Users_UserId",
                table: "AuditLogs",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Categories_Users_CreatedBy",
                table: "Categories",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Categories_Users_UpdatedBy",
                table: "Categories",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Classes_CourseVersions_CourseVersionId",
                table: "Classes",
                column: "CourseVersionId",
                principalTable: "CourseVersions",
                principalColumn: "CourseVersionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Classes_Courses_CourseId",
                table: "Classes",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "CourseId");

            migrationBuilder.AddForeignKey(
                name: "FK_Classes_Users_CreatedBy",
                table: "Classes",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Classes_Users_UpdatedBy",
                table: "Classes",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassSessions_LearningActivities_ActivityId",
                table: "ClassSessions",
                column: "ActivityId",
                principalTable: "LearningActivities",
                principalColumn: "ActivityId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassSessions_Users_CreatedBy",
                table: "ClassSessions",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassSessions_Users_InstructorId",
                table: "ClassSessions",
                column: "InstructorId",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassSessions_Users_UpdatedBy",
                table: "ClassSessions",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_Users_CreatedBy",
                table: "Courses",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_Users_UpdatedBy",
                table: "Courses",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_CourseVersions_Users_CreatedBy",
                table: "CourseVersions",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_CourseVersions_Users_UpdatedBy",
                table: "CourseVersions",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Departments_Users_CreatedBy",
                table: "Departments",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Departments_Users_UpdatedBy",
                table: "Departments",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentAccess_Documents_DocumentId",
                table: "DocumentAccess",
                column: "DocumentId",
                principalTable: "Documents",
                principalColumn: "DocumentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_DocumentVersions_CurrentVersionId",
                table: "Documents",
                column: "CurrentVersionId",
                principalTable: "DocumentVersions",
                principalColumn: "DocumentVersionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Users_CreatedBy",
                table: "Documents",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Users_UpdatedBy",
                table: "Documents",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentVersions_Users_UploadedBy",
                table: "DocumentVersions",
                column: "UploadedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_TrainingAssignments_TrainingAssignmentId",
                table: "Enrollments",
                column: "TrainingAssignmentId",
                principalTable: "TrainingAssignments",
                principalColumn: "TrainingAssignmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_Users_CreatedBy",
                table: "Enrollments",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_Users_FinalizedBy",
                table: "Enrollments",
                column: "FinalizedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_Users_UpdatedBy",
                table: "Enrollments",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_Users_UserId",
                table: "Enrollments",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ForumPosts_Users_CreatedBy",
                table: "ForumPosts",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ForumPosts_Users_UpdatedBy",
                table: "ForumPosts",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_InstructorAssignments_Users_AssignedBy",
                table: "InstructorAssignments",
                column: "AssignedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_InstructorAssignments_Users_UserId",
                table: "InstructorAssignments",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_LearningActivities_Modules_ModuleId",
                table: "LearningActivities",
                column: "ModuleId",
                principalTable: "Modules",
                principalColumn: "ModuleId");

            migrationBuilder.AddForeignKey(
                name: "FK_LearningActivities_Users_CreatedBy",
                table: "LearningActivities",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_LearningActivities_Users_UpdatedBy",
                table: "LearningActivities",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_LearningPathCourses_LearningPaths_LearningPathId",
                table: "LearningPathCourses",
                column: "LearningPathId",
                principalTable: "LearningPaths",
                principalColumn: "LearningPathId");

            migrationBuilder.AddForeignKey(
                name: "FK_LearningPaths_Users_CreatedBy",
                table: "LearningPaths",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_LearningPaths_Users_UpdatedBy",
                table: "LearningPaths",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Modules_Users_CreatedBy",
                table: "Modules",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Modules_Users_UpdatedBy",
                table: "Modules",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Users_UserId",
                table: "Notifications",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Positions_Users_CreatedBy",
                table: "Positions",
                column: "CreatedBy",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Positions_Users_UpdatedBy",
                table: "Positions",
                column: "UpdatedBy",
                principalTable: "Users",
                principalColumn: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Categories_Users_CreatedBy",
                table: "Categories");

            migrationBuilder.DropForeignKey(
                name: "FK_Categories_Users_UpdatedBy",
                table: "Categories");

            migrationBuilder.DropForeignKey(
                name: "FK_Departments_Users_CreatedBy",
                table: "Departments");

            migrationBuilder.DropForeignKey(
                name: "FK_Departments_Users_UpdatedBy",
                table: "Departments");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Users_CreatedBy",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Users_UpdatedBy",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentVersions_Users_UploadedBy",
                table: "DocumentVersions");

            migrationBuilder.DropForeignKey(
                name: "FK_Positions_Users_CreatedBy",
                table: "Positions");

            migrationBuilder.DropForeignKey(
                name: "FK_Positions_Users_UpdatedBy",
                table: "Positions");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Categories_CategoryId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentVersions_Documents_DocumentId",
                table: "DocumentVersions");

            migrationBuilder.DropTable(
                name: "ActivityProgress");

            migrationBuilder.DropTable(
                name: "AssignmentSubmissions");

            migrationBuilder.DropTable(
                name: "Attendances");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "ClassSessions");

            migrationBuilder.DropTable(
                name: "DocumentAccess");

            migrationBuilder.DropTable(
                name: "Enrollments");

            migrationBuilder.DropTable(
                name: "ForumPosts");

            migrationBuilder.DropTable(
                name: "InstructorAssignments");

            migrationBuilder.DropTable(
                name: "LearningPathCourses");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "Questions");

            migrationBuilder.DropTable(
                name: "QuizAttempts");

            migrationBuilder.DropTable(
                name: "UserRoles");

            migrationBuilder.DropTable(
                name: "TrainingAssignments");

            migrationBuilder.DropTable(
                name: "LearningActivities");

            migrationBuilder.DropTable(
                name: "Classes");

            migrationBuilder.DropTable(
                name: "LearningPaths");

            migrationBuilder.DropTable(
                name: "Modules");

            migrationBuilder.DropTable(
                name: "CourseVersions");

            migrationBuilder.DropTable(
                name: "Courses");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Departments");

            migrationBuilder.DropTable(
                name: "Positions");

            migrationBuilder.DropTable(
                name: "Categories");

            migrationBuilder.DropTable(
                name: "Documents");

            migrationBuilder.DropTable(
                name: "DocumentVersions");
        }
    }
}
