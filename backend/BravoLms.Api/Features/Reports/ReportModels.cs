namespace BravoLms.Api.Features.Reports;

// ───────── Bộ lọc chung ─────────

/// <summary>
/// Bộ lọc báo cáo (FR06-01 → 03): kỳ (ngày giờ VN, tính trọn hai đầu), phòng ban (gồm phòng ban con), khóa, lớp, hình thức, chương trình.
/// Tên tham số là <c>f</c> ở controller (không đặt <c>q</c> — xem lưu ý kỹ thuật trong CLAUDE.md).
/// </summary>
public class ReportFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? DepartmentId { get; set; }
    public int? CourseId { get; set; }
    public int? ClassId { get; set; }
    public string? DeliveryMode { get; set; }
    public int? LearningPathId { get; set; }
}

/// <summary>Bộ lọc danh sách hồ sơ đào tạo (QL-10). Kỳ tính theo ngày ghi danh, phòng ban gồm phòng ban con.</summary>
public class LearnerFilter
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Q { get; set; }
    public int? DepartmentId { get; set; }
    public int? PositionId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    /// <summary>
    /// <c>ANY</c> có lượt học, <c>NONE</c> chưa có lượt học; <c>NOT_STARTED</c>, <c>PASSED</c>, <c>FAILED</c>, <c>OVERDUE</c>:
    /// chỉ người có ít nhất một lượt như vậy trong kỳ.
    /// </summary>
    public string? Has { get; set; }
    /// <summary><c>OVERDUE</c>, <c>TOTAL</c>, <c>NAME</c>; mặc định theo mã nhân viên.</summary>
    public string? Sort { get; set; }
}

/// <summary>Cách xuất: <c>xlsx</c> (mặc định) trả tệp Excel; <c>pdf</c> trả dữ liệu đã định dạng để in; <c>preview</c> chỉ trả thông tin và số dòng.</summary>
public class ExportOptions
{
    public string? Format { get; set; }
    /// <summary>Kèm phần chi tiết (với báo cáo có hỗ trợ).</summary>
    public bool Detail { get; set; }
}

/// <summary>Một nhân viên và số lượt ghi danh hợp lệ (không tính Rút/Hủy) theo kết quả.</summary>
public record LearnerRow(int UserId, string EmployeeCode, string FullName, string? DepartmentName, string? PositionName,
    int Total, int InProgress, int Completed, int Passed, int Failed, int Overdue, int NotStarted, int Closed);

/// <summary>Số việc đang chờ QLĐT xử lý (tính tại thời điểm xem, không theo kỳ).</summary>
public record WorkQueue(int VersionsPending, int DocumentsPending, int ClassesDraft, int ClassesToFinalize, int EnrollmentsOverdue);

// ───────── Dòng đọc từ view ─────────

/// <summary>Dòng <c>vw_EnrollmentStatus</c>.</summary>
public class EnrollmentStatusRow
{
    public int EnrollmentId { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public int DepartmentId { get; set; }
    public int? PositionId { get; set; }
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = "";
    public string CourseName { get; set; } = "";
    public string DeliveryMode { get; set; } = "";
    public int CourseVersionId { get; set; }
    public int? ClassId { get; set; }
    public int? TrainingAssignmentId { get; set; }
    public string Source { get; set; } = "";
    public DateTime EnrolledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateOnly? DueDate { get; set; }
    public string Status { get; set; } = "";
    public decimal ProgressPercent { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Result { get; set; }
    public decimal? FinalScore { get; set; }
    public bool IsOverdue { get; set; }
}

/// <summary>Dòng <c>vw_AssessmentResult</c>.</summary>
public class AssessmentResultRow
{
    public int EnrollmentId { get; set; }
    public int UserId { get; set; }
    public int CourseId { get; set; }
    public int CourseVersionId { get; set; }
    public int? ClassId { get; set; }
    public int ActivityId { get; set; }
    public string ActivityTitle { get; set; } = "";
    public string ActivityType { get; set; } = "";
    public bool IsRequired { get; set; }
    public decimal? PassScore { get; set; }
    public int AttemptCount { get; set; }
    public decimal? Score { get; set; }
    public bool IsPassed { get; set; }
    public bool IsLate { get; set; }
}

/// <summary>Dòng <c>vw_ClassAttendance</c>.</summary>
public class ClassAttendanceRow
{
    public int ClassId { get; set; }
    public int EnrollmentId { get; set; }
    public int UserId { get; set; }
    public int SessionId { get; set; }
    public DateTime StartTime { get; set; }
    public string? AttendanceStatus { get; set; }
    public bool IsAttended { get; set; }
}

/// <summary>Dòng <c>vw_PathProgress</c> dùng cho thống kê lượt giao chương trình.</summary>
public class PathAssignmentRow
{
    public int TrainingAssignmentId { get; set; }
    public int UserId { get; set; }
    public int LearningPathId { get; set; }
    public DateTime AssignedAt { get; set; }
    public DateOnly? PathDueDate { get; set; }
    public bool IsRequired { get; set; }
    public bool IsPassed { get; set; }
}

/// <summary>Một lượt giao chương trình đã gom theo khóa bắt buộc.</summary>
public record PathAssignmentStat(int TrainingAssignmentId, int UserId, int LearningPathId, DateTime AssignedAt, DateOnly? DueDate,
    int RequiredCount, int PassedRequired, bool IsCompleted, bool IsOverdue);

// ───────── Dashboard (KPI-01 → KPI-06) ─────────

/// <summary>Một chỉ tiêu: tử số, mẫu số, tỷ lệ (null khi mẫu số 0) — hiện đủ để đối chiếu (BR-14).</summary>
public record KpiValue(string Code, string Name, int Numerator, int Denominator, decimal? Rate, string Definition);

public record MonthPoint(int Year, int Month, int Enrolled, int Completed);

public record TopCourse(int CourseId, string CourseCode, string CourseName, int Total, int Completed, decimal? CompletionRate);

public record StatusSlice(string Status, string Label, int Count);

/// <summary>Tổng hợp theo hình thức học (biểu mẫu BC-DT01).</summary>
public record ModeRow(string DeliveryMode, int Learners, int Total, int Completed, int Closed, int Overdue, int Evaluated, int Passed,
    decimal? CompletionRate, decimal? PassRate);

public record DashboardView(int Enrollments, int Learners, KpiValue[] Kpis, StatusSlice[] Statuses, MonthPoint[] Months,
    TopCourse[] TopCourses, DepartmentRow[] Departments, ModeRow[] Modes);

// ───────── FR06-01 Báo cáo triển khai ─────────

public record DeploymentRow(int CourseId, string CourseCode, string CourseName, string DeliveryMode, int? ClassId, string? ClassCode,
    int Learners, int Total, int NotStarted, int InProgress, int Completed, int Closed, int Overdue, int Excluded,
    decimal? CompletionRate, decimal? OverdueRate);

public record DeploymentReport(DeploymentRow[] Rows, DeploymentRow Totals);

/// <summary>
/// Một đợt giao học hoặc mở đăng ký trong kỳ (theo ngày tạo đợt). <c>People</c> = nhân viên được giao còn hiệu lực (đợt mở đăng ký: null);
/// <c>Enrollments</c> = lượt ghi danh hợp lệ do đợt tạo ra, hoặc lượt tự đăng ký qua đợt mở.
/// </summary>
public record BatchReportRow(Guid BatchId, string Mode, string ContentType, string ContentCode, string ContentName, string? TargetLabel,
    string State, DateTime CreatedAt, DateOnly? DueDate, DateTime? OpenFrom, DateTime? OpenUntil, int? People, int Enrollments, int Completed,
    decimal? CompletionRate);

/// <summary>Dòng chi tiết ghi danh (xuất XLSX theo bộ lọc).</summary>
public record EnrollmentDetailRow(int EnrollmentId, string EmployeeCode, string FullName, string? DepartmentName, string? PositionName,
    string CourseCode, string CourseName, string DeliveryMode, int VersionNo, string? ClassCode, string SourceLabel,
    DateTime EnrolledAt, DateTime? StartedAt, DateOnly? DueDate, string Status, decimal ProgressPercent, DateTime? CompletedAt,
    string? Result, decimal? FinalScore, bool IsOverdue);

// ───────── FR06-02 Báo cáo kết quả ─────────

public record ResultRow(int CourseId, string CourseCode, string CourseName, string DeliveryMode, int Total, int Completed,
    int Evaluated, int Passed, int Failed, decimal? AverageScore, decimal? CompletionRate, decimal? PassRate);

public record ResultReport(ResultRow[] Rows, ResultRow Totals);

public record ActivityResultRow(int ActivityId, int VersionNo, string Title, string ActivityType, bool IsRequired, decimal? PassScore,
    int Learners, int Attempted, int Scored, int Passed, decimal? AverageScore, decimal? PassRate, int Late);

public record CourseResultLearner(int EnrollmentId, string EmployeeCode, string FullName, string? DepartmentName, int VersionNo,
    string? ClassCode, string Status, decimal ProgressPercent, string? Result, decimal? FinalScore, DateTime? CompletedAt, bool IsOverdue);

public record CourseResultDetail(int CourseId, string CourseCode, string CourseName, ResultRow Summary, ActivityResultRow[] Activities,
    CourseResultLearner[] Learners);

// ───────── FR06-03 Phòng ban và chương trình ─────────

public record DepartmentRow(int DepartmentId, string DepartmentCode, string DepartmentName, int Learners, int Total, int Completed,
    int Overdue, decimal? CompletionRate, int PathAssigned, int PathCompleted, int PathOverdue, decimal? PathCompletionRate,
    int Evaluated, int Passed);

public record DepartmentReport(DepartmentRow[] Rows, DepartmentRow Totals);

public record PathRow(int LearningPathId, string Code, string Name, string Status, int RequiredCourses, int Assigned, int Completed,
    int InProgress, int Overdue, decimal? CompletionRate);

/// <summary>Một lượt giao chương trình cho một nhân viên.</summary>
public record PathAssignmentDetailRow(int TrainingAssignmentId, string PathCode, string PathName, string EmployeeCode, string FullName,
    string? DepartmentName, DateTime AssignedAt, DateOnly? DueDate, int RequiredCount, int PassedRequired, string State);

public record PathReport(PathRow[] Rows, PathRow Totals);

// ───────── FR06-04 Lớp phụ trách ─────────

public class ClassReportFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? CourseId { get; set; }
    public string? Status { get; set; }
    public int? InstructorId { get; set; }
}

public record ClassReportRow(int ClassId, string ClassCode, string ClassName, string CourseCode, string CourseName, string Status,
    DateOnly StartDate, DateOnly EndDate, int? Capacity, int Learners, int Completed, int Closed, int Active,
    int AttendanceRequired, int AttendanceAttended, decimal? AttendanceRate, decimal? AverageScore, int PendingGrading,
    decimal? CompletionRate, int VersionNo, int SessionCount, string Instructors);

public record ClassLearnerRow(int EnrollmentId, string EmployeeCode, string FullName, string? DepartmentName, string Status,
    string? Result, decimal ProgressPercent, int SessionsRequired, int SessionsAttended, int SessionsAbsent, decimal? AttendanceRate,
    decimal? AssessmentAverage, int PendingGrading, decimal? FinalScore, DateTime? CompletedAt);

public record ClassReportDetail(ClassReportRow Summary, ClassLearnerRow[] Learners);

/// <summary>Bộ lọc báo cáo khóa tự học; kỳ tính theo ngày ghi danh.</summary>
public class SelfPacedFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

/// <summary>Một khóa Self-paced (kể cả khóa chưa có ai học). Số đếm là lượt ghi danh hợp lệ, không tính Rút/Hủy.</summary>
public record SelfPacedRow(int CourseId, string CourseCode, string CourseName, int Total, int NotStarted, int InProgress, int Completed,
    int Overdue, int Passed, int Failed, int PendingGrading, decimal? AverageScore, decimal? CompletionRate);

public record SelfPacedReport(SelfPacedRow[] Rows, SelfPacedRow Totals);

// ───────── FR06-05 Hồ sơ đào tạo cá nhân ─────────

public record ProfileEnrollment(int EnrollmentId, int CourseId, string CourseCode, string CourseName, string DeliveryMode, int VersionNo,
    int? ClassId, string? ClassCode, string SourceLabel, DateTime EnrolledAt, DateOnly? DueDate, string Status, decimal ProgressPercent,
    string? Result, decimal? FinalScore, DateTime? CompletedAt, bool IsOverdue, decimal? EstimatedHours);

public record ProfilePath(int TrainingAssignmentId, int LearningPathId, string Code, string Name, DateTime AssignedAt, DateOnly? DueDate,
    int RequiredCount, int PassedRequired, bool IsCompleted, bool IsOverdue);

public record ProfileSummary(int Total, int Completed, int Active, int Closed, int Excluded, int Overdue, decimal? AverageScore,
    decimal CompletedHours);

public record TrainingProfile(int UserId, string EmployeeCode, string FullName, string? DepartmentName, string? PositionName,
    ProfileSummary Summary, ProfileEnrollment[] Enrollments, ProfilePath[] Paths);
