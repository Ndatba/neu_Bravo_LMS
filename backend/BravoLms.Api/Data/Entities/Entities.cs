using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Data.Entities;

// 27 bảng theo BRAVO-LMS-Dac-Ta-CSDL-27-Bang.md (mục 3).
// Quy ước kiểu dữ liệu chung (DateTime → datetime2(0), decimal → (5,2)) đặt trong AppDbContext.ConfigureConventions.
// [Unicode(false)] = VARCHAR; chuỗi không có thuộc tính này = NVARCHAR.

/// <summary>4 cột theo dõi (mục 1.2). Được AuditingInterceptor tự điền.</summary>
public abstract class Auditable
{
    public DateTime CreatedAt { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
}

// ───────────── Nhóm A — Hệ thống và tổ chức ─────────────

public class Department : Auditable
{
    public int DepartmentId { get; set; }
    [Unicode(false), MaxLength(20)] public string Code { get; set; } = "";
    [MaxLength(200)] public string Name { get; set; } = "";
    public int? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Position : Auditable
{
    public int PositionId { get; set; }
    [Unicode(false), MaxLength(20)] public string Code { get; set; } = "";
    [MaxLength(150)] public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public class User : Auditable
{
    public int UserId { get; set; }
    [Unicode(false), MaxLength(20)] public string EmployeeCode { get; set; } = "";
    [Unicode(false), MaxLength(50)] public string Username { get; set; } = "";
    [Unicode(false), MaxLength(255)] public string PasswordHash { get; set; } = "";
    [MaxLength(150)] public string FullName { get; set; } = "";
    [Unicode(false), MaxLength(150)] public string Email { get; set; } = "";
    public int DepartmentId { get; set; }
    public int? PositionId { get; set; }
    /// <summary>Ngày vào làm, để tìm nhân viên mới khi giao học; trống = chưa khai.</summary>
    public DateOnly? HireDate { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.UserStatus.Active;
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutUntil { get; set; }
    public DateTime? PasswordChangedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public Department? Department { get; set; }
    public Position? Position { get; set; }
    public List<UserRole> Roles { get; set; } = new();
}

public class UserRole
{
    public int UserId { get; set; }
    [Unicode(false), MaxLength(10)] public string RoleCode { get; set; } = "";
    public int? GrantedBy { get; set; }
    public DateTime GrantedAt { get; set; }
}

public class Notification
{
    public long NotificationId { get; set; }
    public int UserId { get; set; }
    [Unicode(false), MaxLength(30)] public string Type { get; set; } = "";
    [MaxLength(200)] public string Title { get; set; } = "";
    [MaxLength(1000)] public string? Content { get; set; }
    [Unicode(false), MaxLength(30)] public string? RefType { get; set; }
    public int? RefId { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuditLog
{
    public long AuditLogId { get; set; }
    public int? UserId { get; set; }
    [Unicode(false), MaxLength(50)] public string Action { get; set; } = "";
    [Unicode(false), MaxLength(50)] public string EntityType { get; set; } = "";
    public long? EntityId { get; set; }
    [MaxLength(1000)] public string? Note { get; set; }
    public string? DataJson { get; set; }
    [Unicode(false), MaxLength(45)] public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ───────────── Nhóm B — Khóa đào tạo và đánh giá ─────────────

public class Category : Auditable
{
    public int CategoryId { get; set; }
    [Unicode(false), MaxLength(10)] public string CategoryType { get; set; } = "";
    public int? ParentId { get; set; }
    [MaxLength(200)] public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public class Course : Auditable
{
    public int CourseId { get; set; }
    [Unicode(false), MaxLength(30)] public string Code { get; set; } = "";
    [MaxLength(250)] public string Name { get; set; } = "";
    public int CategoryId { get; set; }
    [Unicode(false), MaxLength(20)] public string DeliveryMode { get; set; } = "";
    public string? Description { get; set; }
    public string? Objectives { get; set; }
    [MaxLength(500)] public string? TargetAudience { get; set; }
    [Unicode(false), MaxLength(500)] public string? ThumbnailPath { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.CourseStatus.Active;
    public bool ForumEnabled { get; set; } = true;
    public bool ForumReadOnly { get; set; }

    public List<CourseVersion> Versions { get; set; } = new();
}

public class CourseVersion : Auditable
{
    public int CourseVersionId { get; set; }
    public int CourseId { get; set; }
    public int VersionNo { get; set; }
    [Precision(5, 1)] public decimal? EstimatedHours { get; set; }
    public int? DefaultCompletionDays { get; set; }
    [MaxLength(1000)] public string? ChangeNote { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.VersionStatus.Draft;
    [MaxLength(1000)] public string? ReviewNote { get; set; }
    public DateTime? PublishedAt { get; set; }

    public Course? Course { get; set; }
    public List<Module> Modules { get; set; } = new();
}

public class Module : Auditable
{
    public int ModuleId { get; set; }
    public int CourseVersionId { get; set; }
    [MaxLength(250)] public string Title { get; set; } = "";
    public int SortOrder { get; set; }

    public List<LearningActivity> Activities { get; set; } = new();
}

public class LearningActivity : Auditable
{
    public int ActivityId { get; set; }
    public int ModuleId { get; set; }
    public int CourseVersionId { get; set; }
    [MaxLength(250)] public string Title { get; set; } = "";
    public string? Description { get; set; }
    [Unicode(false), MaxLength(20)] public string ActivityType { get; set; } = "";
    public bool IsRequired { get; set; } = true;
    public int SortOrder { get; set; }
    public int? EstimatedMinutes { get; set; }
    public int? PrerequisiteActivityId { get; set; }
    // Học liệu (VIDEO, DOCUMENT)
    [Unicode(false), MaxLength(500)] public string? ContentPath { get; set; }
    public int? DocumentVersionId { get; set; }
    public int? VideoDurationSec { get; set; }
    public byte? MinWatchPercent { get; set; }
    public bool RequireReadConfirm { get; set; }
    // Quiz
    public int? TimeLimitMinutes { get; set; }
    public int? MaxAttempts { get; set; }
    // Bài tập
    public string? Instructions { get; set; }
    public int? DueOffsetDays { get; set; }
    public bool AllowResubmit { get; set; }
    // Dùng chung QUIZ / ASSIGNMENT
    public decimal? PassScore { get; set; }
    // Buổi học
    public bool RequireAttendance { get; set; } = true;
}

public class Question : Auditable
{
    public int QuestionId { get; set; }
    public int ActivityId { get; set; }
    [Unicode(false), MaxLength(20)] public string QuestionType { get; set; } = "";
    public string Content { get; set; } = "";
    public string OptionsJson { get; set; } = "[]";
    public int SortOrder { get; set; }
}

public class InstructorAssignment
{
    public int InstructorAssignmentId { get; set; }
    public int UserId { get; set; }
    public int? CourseId { get; set; }
    public int? ClassId { get; set; }
    public bool IsPrimary { get; set; }
    public int AssignedBy { get; set; }
    public DateTime AssignedAt { get; set; }
}

// ───────────── Nhóm C — Kho tài liệu ─────────────

public class Document : Auditable
{
    public int DocumentId { get; set; }
    public int CategoryId { get; set; }
    [MaxLength(300)] public string Title { get; set; } = "";
    public string? Description { get; set; }
    [MaxLength(500)] public string? Keywords { get; set; }
    [Unicode(false), MaxLength(20)] public string Visibility { get; set; } = Domain.Visibility.All_;
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.DocumentStatus.Draft;
    public int? CurrentVersionId { get; set; }
}

public class DocumentVersion
{
    public int DocumentVersionId { get; set; }
    public int DocumentId { get; set; }
    public int VersionNo { get; set; }
    [Unicode(false), MaxLength(500)] public string FilePath { get; set; } = "";
    [MaxLength(255)] public string FileName { get; set; } = "";
    [Unicode(false), MaxLength(100)] public string MimeType { get; set; } = "";
    public long FileSizeBytes { get; set; }
    [MaxLength(1000)] public string? ChangeNote { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.DocumentVersionStatus.Draft;
    [MaxLength(1000)] public string? ReviewNote { get; set; }
    public int UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; }
}

public class DocumentAccess
{
    public int DocumentAccessId { get; set; }
    public int DocumentId { get; set; }
    public int? DepartmentId { get; set; }
    [Unicode(false), MaxLength(10)] public string? RoleCode { get; set; }
}

// ───────────── Nhóm D — Tổ chức đào tạo ─────────────

public class LearningPath : Auditable
{
    public int LearningPathId { get; set; }
    [Unicode(false), MaxLength(30)] public string Code { get; set; } = "";
    [MaxLength(250)] public string Name { get; set; } = "";
    public string? Description { get; set; }
    public int? DefaultDurationDays { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.PathStatus.Draft;
}

public class LearningPathCourse
{
    public int LearningPathId { get; set; }
    public int CourseId { get; set; }
    public int SortOrder { get; set; }
    public bool IsRequired { get; set; } = true;
    public int? PrerequisiteCourseId { get; set; }
    public bool AcceptPriorResult { get; set; } = true;
}

public class TrainingAssignment : Auditable
{
    public int TrainingAssignmentId { get; set; }
    public Guid BatchId { get; set; }
    [Unicode(false), MaxLength(10)] public string Mode { get; set; } = "";
    public int? CourseVersionId { get; set; }
    public int? ClassId { get; set; }
    public int? LearningPathId { get; set; }
    [Unicode(false), MaxLength(20)] public string TargetType { get; set; } = "";
    public int? TargetId { get; set; }
    [MaxLength(200)] public string? TargetLabel { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTime? OpenFrom { get; set; }
    public DateTime? OpenUntil { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.AssignmentStatus.Active;
}

public class Class : Auditable
{
    public int ClassId { get; set; }
    public int CourseVersionId { get; set; }
    public int CourseId { get; set; }
    [Unicode(false), MaxLength(30)] public string Code { get; set; } = "";
    [MaxLength(250)] public string Name { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int? Capacity { get; set; }
    public int EnrolledCount { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.ClassStatus.Draft;
    public bool ForumEnabled { get; set; }
    public bool ForumReadOnly { get; set; }
}

public class ClassSession : Auditable
{
    public int SessionId { get; set; }
    public int ClassId { get; set; }
    public int CourseVersionId { get; set; }
    public int ActivityId { get; set; }
    public int InstructorId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    [MaxLength(300)] public string? Location { get; set; }
    [Unicode(false), MaxLength(500)] public string? MeetingUrl { get; set; }
    [MaxLength(1000)] public string? Preparation { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.SessionStatus.Planned;
}

public class Enrollment : Auditable
{
    public int EnrollmentId { get; set; }
    public int UserId { get; set; }
    public int CourseId { get; set; }
    public int CourseVersionId { get; set; }
    public int? ClassId { get; set; }
    public int? TrainingAssignmentId { get; set; }
    [Unicode(false), MaxLength(10)] public string Source { get; set; } = "";
    public DateTime EnrolledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateOnly? DueDate { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.EnrollmentStatus.NotStarted;
    public decimal ProgressPercent { get; set; }
    public DateTime? CompletedAt { get; set; }
    [Unicode(false), MaxLength(10)] public string? Result { get; set; }
    public decimal? FinalScore { get; set; }
    public int? FinalizedBy { get; set; }
    public DateTime? FinalizedAt { get; set; }
}

// ───────────── Nhóm E — Học tập ─────────────

public class ActivityProgress
{
    public int EnrollmentId { get; set; }
    public int ActivityId { get; set; }
    public int CourseVersionId { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.ProgressStatus.NotStarted;
    public int? WatchedSeconds { get; set; }
    public int? LastPositionSec { get; set; }
    public DateTime? ReadConfirmedAt { get; set; }
    public decimal? BestScore { get; set; }
    public DateTime? LastAccessAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class QuizAttempt
{
    public long QuizAttemptId { get; set; }
    public int EnrollmentId { get; set; }
    public int ActivityId { get; set; }
    public int CourseVersionId { get; set; }
    public int AttemptNo { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public string? AnswersJson { get; set; }
    public decimal? Score { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.AttemptStatus.InProgress;
}

public class AssignmentSubmission
{
    public int SubmissionId { get; set; }
    public int EnrollmentId { get; set; }
    public int ActivityId { get; set; }
    public int CourseVersionId { get; set; }
    public int SubmissionNo { get; set; }
    [Unicode(false), MaxLength(500)] public string FilePath { get; set; } = "";
    [MaxLength(255)] public string FileName { get; set; } = "";
    public DateTime SubmittedAt { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = Domain.SubmissionStatus.Submitted;
    public decimal? Score { get; set; }
    [MaxLength(2000)] public string? Feedback { get; set; }
    public int? GradedBy { get; set; }
    public DateTime? GradedAt { get; set; }
}

public class Attendance
{
    public int SessionId { get; set; }
    public int EnrollmentId { get; set; }
    public int ClassId { get; set; }
    [Unicode(false), MaxLength(20)] public string Status { get; set; } = "";
    [MaxLength(500)] public string? Note { get; set; }
    public int RecordedBy { get; set; }
    public DateTime RecordedAt { get; set; }
}

// ───────────── Nhóm F — Diễn đàn ─────────────

public class ForumPost : Auditable
{
    public int PostId { get; set; }
    public int CourseId { get; set; }
    public int? ClassId { get; set; }
    public int? ParentPostId { get; set; }
    [MaxLength(250)] public string? Title { get; set; }
    public string Content { get; set; } = "";
    [Unicode(false), MaxLength(500)] public string? AttachmentPath { get; set; }
    [MaxLength(255)] public string? AttachmentName { get; set; }
    public bool IsPinned { get; set; }
    public bool IsHidden { get; set; }
    public int? AcceptedReplyId { get; set; }
}
