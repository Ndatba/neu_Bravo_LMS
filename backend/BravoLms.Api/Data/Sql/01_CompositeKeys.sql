-- Khóa ngoại kép (BR-02, BR-07, BR-08, C-02) và các ràng buộc UNIQUE làm đích cho chúng.
-- EF Core không mô tả gọn được các khóa ngoại dùng chung cột, nên tạo bằng SQL.
-- Khóa ngoại có cột NULL (ví dụ PrerequisiteActivityId, ClassId) không bị kiểm tra khi cột đó NULL.

-- ===== Đích của khóa ngoại kép =====
ALTER TABLE dbo.CourseVersions     ADD CONSTRAINT UQ_CourseVersions_Id_Course      UNIQUE (CourseVersionId, CourseId);
ALTER TABLE dbo.Modules            ADD CONSTRAINT UQ_Modules_Id_Version            UNIQUE (ModuleId, CourseVersionId);
ALTER TABLE dbo.LearningActivities ADD CONSTRAINT UQ_LearningActivities_Id_Version UNIQUE (ActivityId, CourseVersionId);
ALTER TABLE dbo.Classes            ADD CONSTRAINT UQ_Classes_Id_Version            UNIQUE (ClassId, CourseVersionId);
ALTER TABLE dbo.ClassSessions      ADD CONSTRAINT UQ_ClassSessions_Id_Class        UNIQUE (SessionId, ClassId);
ALTER TABLE dbo.Enrollments        ADD CONSTRAINT UQ_Enrollments_Id_Version        UNIQUE (EnrollmentId, CourseVersionId);
ALTER TABLE dbo.Enrollments        ADD CONSTRAINT UQ_Enrollments_Id_Class          UNIQUE (EnrollmentId, ClassId);

-- ===== Khóa đào tạo =====
-- Hoạt động thuộc đúng chương của cùng phiên bản
ALTER TABLE dbo.LearningActivities ADD CONSTRAINT FK2_LearningActivities_Module
    FOREIGN KEY (ModuleId, CourseVersionId) REFERENCES dbo.Modules (ModuleId, CourseVersionId);
-- Hoạt động tiên quyết cùng phiên bản (C-02)
ALTER TABLE dbo.LearningActivities ADD CONSTRAINT FK2_LearningActivities_Prerequisite
    FOREIGN KEY (PrerequisiteActivityId, CourseVersionId) REFERENCES dbo.LearningActivities (ActivityId, CourseVersionId);

-- ===== Chương trình =====
-- Khóa tiên quyết phải thuộc cùng chương trình
ALTER TABLE dbo.LearningPathCourses ADD CONSTRAINT FK2_LearningPathCourses_Prerequisite
    FOREIGN KEY (LearningPathId, PrerequisiteCourseId) REFERENCES dbo.LearningPathCourses (LearningPathId, CourseId);

-- ===== Lớp, buổi học =====
ALTER TABLE dbo.Classes ADD CONSTRAINT FK2_Classes_CourseVersion
    FOREIGN KEY (CourseVersionId, CourseId) REFERENCES dbo.CourseVersions (CourseVersionId, CourseId);
ALTER TABLE dbo.ClassSessions ADD CONSTRAINT FK2_ClassSessions_Class
    FOREIGN KEY (ClassId, CourseVersionId) REFERENCES dbo.Classes (ClassId, CourseVersionId);
ALTER TABLE dbo.ClassSessions ADD CONSTRAINT FK2_ClassSessions_Activity
    FOREIGN KEY (ActivityId, CourseVersionId) REFERENCES dbo.LearningActivities (ActivityId, CourseVersionId);

-- ===== Ghi danh (C-08, BR-02) =====
ALTER TABLE dbo.Enrollments ADD CONSTRAINT FK2_Enrollments_CourseVersion
    FOREIGN KEY (CourseVersionId, CourseId) REFERENCES dbo.CourseVersions (CourseVersionId, CourseId);
ALTER TABLE dbo.Enrollments ADD CONSTRAINT FK2_Enrollments_Class
    FOREIGN KEY (ClassId, CourseVersionId) REFERENCES dbo.Classes (ClassId, CourseVersionId);

-- ===== Học tập (BR-07): tiến độ, quiz, bài nộp thuộc đúng ghi danh và hoạt động của cùng phiên bản =====
ALTER TABLE dbo.ActivityProgress ADD CONSTRAINT FK2_ActivityProgress_Enrollment
    FOREIGN KEY (EnrollmentId, CourseVersionId) REFERENCES dbo.Enrollments (EnrollmentId, CourseVersionId);
ALTER TABLE dbo.ActivityProgress ADD CONSTRAINT FK2_ActivityProgress_Activity
    FOREIGN KEY (ActivityId, CourseVersionId) REFERENCES dbo.LearningActivities (ActivityId, CourseVersionId);

ALTER TABLE dbo.QuizAttempts ADD CONSTRAINT FK2_QuizAttempts_Enrollment
    FOREIGN KEY (EnrollmentId, CourseVersionId) REFERENCES dbo.Enrollments (EnrollmentId, CourseVersionId);
ALTER TABLE dbo.QuizAttempts ADD CONSTRAINT FK2_QuizAttempts_Activity
    FOREIGN KEY (ActivityId, CourseVersionId) REFERENCES dbo.LearningActivities (ActivityId, CourseVersionId);

ALTER TABLE dbo.AssignmentSubmissions ADD CONSTRAINT FK2_AssignmentSubmissions_Enrollment
    FOREIGN KEY (EnrollmentId, CourseVersionId) REFERENCES dbo.Enrollments (EnrollmentId, CourseVersionId);
ALTER TABLE dbo.AssignmentSubmissions ADD CONSTRAINT FK2_AssignmentSubmissions_Activity
    FOREIGN KEY (ActivityId, CourseVersionId) REFERENCES dbo.LearningActivities (ActivityId, CourseVersionId);

-- ===== Điểm danh (BR-08): học viên phải thuộc lớp của buổi =====
ALTER TABLE dbo.Attendances ADD CONSTRAINT FK2_Attendances_Session
    FOREIGN KEY (SessionId, ClassId) REFERENCES dbo.ClassSessions (SessionId, ClassId);
ALTER TABLE dbo.Attendances ADD CONSTRAINT FK2_Attendances_Enrollment
    FOREIGN KEY (EnrollmentId, ClassId) REFERENCES dbo.Enrollments (EnrollmentId, ClassId);
