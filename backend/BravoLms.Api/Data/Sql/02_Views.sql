-- 4 view báo cáo (mục 5 đặc tả CSDL). "Hôm nay" tính theo giờ Việt Nam (UTC+7).
-- Quy tắc mẫu số (BR-14): loại trừ ghi danh WITHDRAWN, CANCELLED.

CREATE VIEW dbo.vw_EnrollmentStatus AS
SELECT e.EnrollmentId, e.UserId, u.FullName, u.DepartmentId, u.PositionId,
       e.CourseId, c.Code AS CourseCode, c.Name AS CourseName, c.DeliveryMode,
       e.CourseVersionId, e.ClassId, e.TrainingAssignmentId, e.Source,
       e.EnrolledAt, e.StartedAt, e.DueDate, e.Status, e.ProgressPercent,
       e.CompletedAt, e.Result, e.FinalScore,
       CAST(CASE WHEN e.Status IN ('NOT_STARTED', 'IN_PROGRESS')
                  AND e.DueDate < CAST(DATEADD(HOUR, 7, SYSUTCDATETIME()) AS date)
                 THEN 1 ELSE 0 END AS bit) AS IsOverdue
FROM dbo.Enrollments e
JOIN dbo.Users u   ON u.UserId = e.UserId
JOIN dbo.Courses c ON c.CourseId = e.CourseId;
GO

-- Tiến độ chương trình (BR-16, mục 4.4 tài liệu thống nhất nghiệp vụ):
-- mỗi dòng = một lượt giao chương trình cho một nhân viên × một khóa trong chương trình.
-- Khóa được công nhận khi nhân viên có ghi danh cùng CourseId, đã COMPLETED/PASSED,
-- và (AcceptPriorResult = 1 hoặc ghi danh bắt đầu sau thời điểm giao). Lấy ghi danh hoàn thành sớm nhất.
CREATE VIEW dbo.vw_PathProgress AS
SELECT ta.TrainingAssignmentId, ta.TargetId AS UserId, ta.LearningPathId,
       ta.CreatedAt AS AssignedAt, ta.DueDate AS PathDueDate,
       lpc.CourseId, lpc.IsRequired, lpc.SortOrder, lpc.AcceptPriorResult,
       rec.EnrollmentId AS RecognizedEnrollmentId,
       rec.CompletedAt  AS RecognizedCompletedAt,
       CAST(CASE WHEN rec.EnrollmentId IS NULL THEN 0 ELSE 1 END AS bit) AS IsPassed,
       CAST(CASE WHEN rec.EnrollmentId IS NOT NULL
                  AND (ta.TrainingAssignmentId <> rec.TrainingAssignmentId OR rec.TrainingAssignmentId IS NULL)
                 THEN 1 ELSE 0 END AS bit) AS IsRecognizedFromOther,
       cur.EnrollmentId    AS CurrentEnrollmentId,
       cur.ProgressPercent AS CurrentProgressPercent,
       CAST(CASE WHEN ta.DueDate IS NULL THEN 0
                 WHEN rec.EnrollmentId IS NULL
                      AND ta.DueDate < CAST(DATEADD(HOUR, 7, SYSUTCDATETIME()) AS date) THEN 1
                 WHEN rec.EnrollmentId IS NOT NULL
                      AND ta.DueDate < CAST(DATEADD(HOUR, 7, rec.CompletedAt) AS date) THEN 1
                 ELSE 0 END AS bit) AS IsOverdue
FROM dbo.TrainingAssignments ta
JOIN dbo.LearningPathCourses lpc ON lpc.LearningPathId = ta.LearningPathId
OUTER APPLY (
    SELECT TOP 1 e.EnrollmentId, e.CompletedAt, e.TrainingAssignmentId
    FROM dbo.Enrollments e
    WHERE e.UserId = ta.TargetId AND e.CourseId = lpc.CourseId
      AND e.Status = 'COMPLETED' AND e.Result = 'PASSED'
      AND (lpc.AcceptPriorResult = 1 OR e.EnrolledAt >= ta.CreatedAt)
    ORDER BY e.CompletedAt, e.EnrollmentId
) rec
OUTER APPLY (
    SELECT TOP 1 e.EnrollmentId, e.ProgressPercent
    FROM dbo.Enrollments e
    WHERE e.UserId = ta.TargetId AND e.CourseId = lpc.CourseId
      AND e.Status IN ('NOT_STARTED', 'IN_PROGRESS')
) cur
WHERE ta.Mode = 'ASSIGN' AND ta.Status = 'ACTIVE' AND ta.LearningPathId IS NOT NULL;
GO

-- Học viên × buổi học có yêu cầu điểm danh (FR06-04, KPI-05)
CREATE VIEW dbo.vw_ClassAttendance AS
SELECT e.ClassId, e.EnrollmentId, e.UserId,
       s.SessionId, s.ActivityId, s.StartTime, s.EndTime,
       a.Status AS AttendanceStatus,
       CAST(CASE WHEN a.Status IN ('PRESENT', 'LATE') THEN 1 ELSE 0 END AS bit) AS IsAttended
FROM dbo.Enrollments e
JOIN dbo.ClassSessions s       ON s.ClassId = e.ClassId AND s.Status <> 'CANCELLED'
JOIN dbo.LearningActivities la ON la.ActivityId = s.ActivityId AND la.RequireAttendance = 1
LEFT JOIN dbo.Attendances a    ON a.SessionId = s.SessionId AND a.EnrollmentId = e.EnrollmentId
WHERE e.ClassId IS NOT NULL AND e.Status NOT IN ('WITHDRAWN', 'CANCELLED');
GO

-- Kết quả quiz/bài tập theo ghi danh × hoạt động (FR06-02, KPI-03).
-- Quiz: điểm cao nhất (PL-01). Bài tập: điểm của lần chấm gần nhất.
-- Hạn nộp bài tập = hết ngày (giờ VN) của [ngày bắt đầu lớp | ngày ghi danh] + DueOffsetDays, quy về UTC.
CREATE VIEW dbo.vw_AssessmentResult AS
SELECT e.EnrollmentId, e.UserId, e.CourseId, e.CourseVersionId, e.ClassId,
       la.ActivityId, la.Title AS ActivityTitle, la.ActivityType, la.IsRequired, la.PassScore,
       CASE la.ActivityType WHEN 'QUIZ' THEN q.AttemptCount ELSE sub.SubmissionCount END AS AttemptCount,
       sc.Score,
       CAST(CASE WHEN sc.Score IS NOT NULL AND sc.Score >= la.PassScore THEN 1 ELSE 0 END AS bit) AS IsPassed,
       due.DueAt,
       sub.FirstSubmittedAt,
       CAST(CASE WHEN la.ActivityType = 'ASSIGNMENT' AND due.DueAt IS NOT NULL
                  AND sub.FirstSubmittedAt > due.DueAt THEN 1 ELSE 0 END AS bit) AS IsLate
FROM dbo.Enrollments e
JOIN dbo.LearningActivities la ON la.CourseVersionId = e.CourseVersionId AND la.ActivityType IN ('QUIZ', 'ASSIGNMENT')
LEFT JOIN dbo.Classes cl ON cl.ClassId = e.ClassId
OUTER APPLY (
    SELECT COUNT(*) AS AttemptCount, MAX(qa.Score) AS BestScore
    FROM dbo.QuizAttempts qa
    WHERE qa.EnrollmentId = e.EnrollmentId AND qa.ActivityId = la.ActivityId AND qa.Status <> 'IN_PROGRESS'
) q
OUTER APPLY (
    SELECT COUNT(*) AS SubmissionCount, MIN(s.SubmittedAt) AS FirstSubmittedAt,
           (SELECT TOP 1 s2.Score FROM dbo.AssignmentSubmissions s2
            WHERE s2.EnrollmentId = e.EnrollmentId AND s2.ActivityId = la.ActivityId AND s2.Status = 'GRADED'
            ORDER BY s2.GradedAt DESC, s2.SubmissionId DESC) AS LastGradedScore
    FROM dbo.AssignmentSubmissions s
    WHERE s.EnrollmentId = e.EnrollmentId AND s.ActivityId = la.ActivityId
) sub
CROSS APPLY (
    SELECT CASE la.ActivityType WHEN 'QUIZ' THEN q.BestScore ELSE sub.LastGradedScore END AS Score
) sc
CROSS APPLY (
    SELECT CASE WHEN la.ActivityType <> 'ASSIGNMENT' OR la.DueOffsetDays IS NULL THEN NULL
                ELSE DATEADD(HOUR, -7, DATEADD(DAY, la.DueOffsetDays + 1,
                         CAST(COALESCE(cl.StartDate, CAST(DATEADD(HOUR, 7, e.EnrolledAt) AS date)) AS datetime2(0))))
           END AS DueAt
) due
WHERE e.Status NOT IN ('WITHDRAWN', 'CANCELLED');
