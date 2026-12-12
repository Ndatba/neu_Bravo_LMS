namespace BravoLms.Api.Domain;

// Mã trạng thái và danh mục giá trị — khớp mục 1.3 của BRAVO-LMS-Dac-Ta-CSDL-27-Bang.md.
// Mọi giá trị đều có ràng buộc CHECK tương ứng trong CSDL (Data/Configurations).

public static class RoleCodes
{
    public const string Employee = "EMP";
    public const string Instructor = "INS";
    public const string TrainingManager = "TM";
    public const string Admin = "ADM";
    public static readonly string[] All = { Employee, Instructor, TrainingManager, Admin };
}

public static class UserStatus
{
    public const string Active = "ACTIVE";
    public const string Locked = "LOCKED";
    public static readonly string[] All = { Active, Locked };
}

public static class CategoryTypes
{
    public const string Course = "COURSE";
    public const string Document = "DOCUMENT";
    public static readonly string[] All = { Course, Document };
}

public static class DeliveryModes
{
    public const string SelfPaced = "SELF_PACED";
    public const string Blended = "BLENDED";
    public static readonly string[] All = { SelfPaced, Blended };
}

public static class CourseStatus
{
    public const string Active = "ACTIVE";
    public const string Archived = "ARCHIVED";
    public static readonly string[] All = { Active, Archived };
}

public static class VersionStatus
{
    public const string Draft = "DRAFT";
    public const string Pending = "PENDING";
    public const string Published = "PUBLISHED";
    public const string Archived = "ARCHIVED";
    public static readonly string[] All = { Draft, Pending, Published, Archived };
}

public static class ActivityTypes
{
    public const string Video = "VIDEO";
    public const string Document = "DOCUMENT";
    public const string Quiz = "QUIZ";
    public const string Assignment = "ASSIGNMENT";
    public const string Session = "SESSION";
    public static readonly string[] All = { Video, Document, Quiz, Assignment, Session };
}

public static class QuestionTypes
{
    public const string Single = "SINGLE";
    public const string Multiple = "MULTIPLE";
    public const string TrueFalse = "TRUE_FALSE";
    public static readonly string[] All = { Single, Multiple, TrueFalse };
}

public static class DocumentStatus
{
    public const string Draft = "DRAFT";
    public const string Pending = "PENDING";
    public const string Published = "PUBLISHED";
    public const string Unpublished = "UNPUBLISHED";
    public static readonly string[] All = { Draft, Pending, Published, Unpublished };
}

public static class DocumentVersionStatus
{
    public const string Draft = "DRAFT";
    public const string Pending = "PENDING";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";
    public static readonly string[] All = { Draft, Pending, Approved, Rejected };
}

public static class Visibility
{
    public const string All_ = "ALL";
    public const string Restricted = "RESTRICTED";
    public static readonly string[] All = { All_, Restricted };
}

public static class PathStatus
{
    public const string Draft = "DRAFT";
    public const string Active = "ACTIVE";
    public const string Archived = "ARCHIVED";
    public static readonly string[] All = { Draft, Active, Archived };
}

public static class AssignmentModes
{
    public const string Assign = "ASSIGN";
    public const string Open = "OPEN";
    public static readonly string[] All = { Assign, Open };
}

public static class TargetTypes
{
    public const string All_ = "ALL";
    public const string Department = "DEPARTMENT";
    public const string Position = "POSITION";
    public const string User = "USER";
    public static readonly string[] All = { All_, Department, Position, User };
}

public static class AssignmentStatus
{
    public const string Active = "ACTIVE";
    public const string Cancelled = "CANCELLED";
    public static readonly string[] All = { Active, Cancelled };
}

public static class ClassStatus
{
    public const string Draft = "DRAFT";
    public const string Scheduled = "SCHEDULED";
    public const string InProgress = "IN_PROGRESS";
    public const string Completed = "COMPLETED";
    public const string Cancelled = "CANCELLED";
    public static readonly string[] All = { Draft, Scheduled, InProgress, Completed, Cancelled };
}

public static class SessionStatus
{
    public const string Planned = "PLANNED";
    public const string Done = "DONE";
    public const string Cancelled = "CANCELLED";
    public static readonly string[] All = { Planned, Done, Cancelled };
}

public static class EnrollmentSources
{
    public const string Assigned = "ASSIGNED";
    public const string Self = "SELF";
    public static readonly string[] All = { Assigned, Self };
}

public static class EnrollmentStatus
{
    public const string NotStarted = "NOT_STARTED";
    public const string InProgress = "IN_PROGRESS";
    public const string Completed = "COMPLETED";
    public const string Closed = "CLOSED";
    public const string Withdrawn = "WITHDRAWN";
    public const string Cancelled = "CANCELLED";
    public static readonly string[] All = { NotStarted, InProgress, Completed, Closed, Withdrawn, Cancelled };
    /// <summary>Trạng thái đang hiệu lực — dùng cho BR-15.</summary>
    public static readonly string[] Active = { NotStarted, InProgress };
}

public static class EnrollmentResults
{
    public const string Passed = "PASSED";
    public const string Failed = "FAILED";
    public static readonly string[] All = { Passed, Failed };
}

public static class ProgressStatus
{
    public const string NotStarted = "NOT_STARTED";
    public const string InProgress = "IN_PROGRESS";
    public const string Completed = "COMPLETED";
    public static readonly string[] All = { NotStarted, InProgress, Completed };
}

public static class AttemptStatus
{
    public const string InProgress = "IN_PROGRESS";
    public const string Submitted = "SUBMITTED";
    public const string Expired = "EXPIRED";
    public static readonly string[] All = { InProgress, Submitted, Expired };
}

public static class SubmissionStatus
{
    public const string Submitted = "SUBMITTED";
    public const string Graded = "GRADED";
    public static readonly string[] All = { Submitted, Graded };
}

public static class AttendanceStatus
{
    public const string Present = "PRESENT";
    public const string Absent = "ABSENT";
    /// <summary>Vắng có phép: bắt buộc ghi lý do, không tính là tham dự.</summary>
    public const string Excused = "EXCUSED";
    public static readonly string[] All = { Present, Absent, Excused };
}

/// <summary>Notifications.Type (mục 3.5 đặc tả CSDL).</summary>
public static class NotificationTypes
{
    public const string Assignment = "ASSIGNMENT";
    public const string Schedule = "SCHEDULE";
    public const string DueReminder = "DUE_REMINDER";
    public const string Review = "REVIEW";
    public const string Publish = "PUBLISH";
    public const string Enrollment = "ENROLLMENT";
    public const string Grade = "GRADE";
    public const string ForumReply = "FORUM_REPLY";
}

/// <summary>Notifications.RefType — loại đối tượng để điều hướng khi bấm thông báo.</summary>
public static class NotificationRefs
{
    public const string Course = "COURSE";
    public const string CourseVersion = "COURSE_VERSION";
    public const string Enrollment = "ENROLLMENT";
    /// <summary>Khóa trong danh mục khám phá (RefId = CourseId) — nhân viên xem và tự đăng ký.</summary>
    public const string Catalog = "CATALOG";
    public const string Class = "CLASS";
    public const string Session = "SESSION";
    public const string ForumPost = "FORUM_POST";
    public const string Document = "DOCUMENT";
    /// <summary>Lượt giao học (TrainingAssignments) — mở trang Nhiệm vụ được giao.</summary>
    public const string Assignment = "ASSIGNMENT";
    public const string LearningPath = "LEARNING_PATH";
}
