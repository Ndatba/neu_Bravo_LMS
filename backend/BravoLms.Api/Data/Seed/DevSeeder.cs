using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Data.Seed;

/// <summary>
/// Dữ liệu mẫu nhỏ cho môi trường phát triển/demo. Chỉ chạy khi bảng Users còn trống.
/// Tên người, email là giả lập (miền .test). Mọi tài khoản dùng chung mật khẩu demo <see cref="DemoPassword"/>.
///
/// Kịch bản có sẵn để demo các quy tắc chính:
///  • nv.an đã Đạt "SQL cơ bản" từ trước (tự đăng ký) rồi được giao chương trình Onboarding
///    → chương trình công nhận khóa SQL (T3, BR-16), không tạo ghi danh mới.
///  • nv.binh được giao cùng chương trình → có ghi danh mới cho từng khóa (T1).
///  • Lớp Blended TK-201-2027-01 có 2 học viên (EnrolledCount = 2), 1 buổi học, 1 chủ đề diễn đàn.
/// </summary>
public static class DevSeeder
{
    public const string DemoPassword = "Bravo@2027";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<User> hasher, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct)) return;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = DateTime.UtcNow;

        // ===== Tổ chức =====
        var dDaoTao = new Department { Code = "PDT", Name = "Phòng Đào tạo" };
        var dTrienKhai = new Department { Code = "PTK", Name = "Phòng Triển khai" };
        var dLapTrinh = new Department { Code = "PLT", Name = "Phòng Lập trình" };
        db.Departments.AddRange(dDaoTao, dTrienKhai, dLapTrinh);

        var pNhanVien = new Position { Code = "NV", Name = "Nhân viên" };
        var pTruongNhom = new Position { Code = "TN", Name = "Trưởng nhóm" };
        var pTruongPhong = new Position { Code = "TP", Name = "Trưởng phòng" };
        db.Positions.AddRange(pNhanVien, pTruongNhom, pTruongPhong);
        await db.SaveChangesAsync(ct);

        User U(string code, string username, string name, Department d, Position p, params string[] roles)
        {
            var u = new User
            {
                EmployeeCode = code, Username = username, FullName = name, Email = $"{username}@bravo.test",
                DepartmentId = d.DepartmentId, PositionId = p.PositionId, PasswordChangedAt = now.AddDays(-30),
                HireDate = DateOnly.FromDateTime(now).AddDays(-500),
            };
            u.PasswordHash = hasher.HashPassword(u, DemoPassword);
            u.Roles = roles.Select(r => new UserRole { RoleCode = r, GrantedAt = now }).ToList();
            return u;
        }

        var admin = U("BR0001", "admin", "Quản trị hệ thống", dDaoTao, pNhanVien, RoleCodes.Admin);
        var qldt = U("BR0002", "qldt", "Trần Thu Hà", dDaoTao, pTruongPhong, RoleCodes.TrainingManager, RoleCodes.Employee);
        var gvLan = U("BR0101", "gv.lan", "Nguyễn Thị Lan", dLapTrinh, pTruongNhom, RoleCodes.Instructor, RoleCodes.Employee);
        var gvMinh = U("BR0102", "gv.minh", "Lê Văn Minh", dTrienKhai, pTruongNhom, RoleCodes.Instructor, RoleCodes.Employee);
        var nvAn = U("BR0201", "nv.an", "Phạm Minh An", dTrienKhai, pNhanVien, RoleCodes.Employee);
        var nvBinh = U("BR0202", "nv.binh", "Hoàng Gia Bình", dTrienKhai, pNhanVien, RoleCodes.Employee);
        var nvChi = U("BR0203", "nv.chi", "Đỗ Khánh Chi", dLapTrinh, pNhanVien, RoleCodes.Employee);
        db.Users.AddRange(admin, qldt, gvLan, gvMinh, nvAn, nvBinh, nvChi);
        await db.SaveChangesAsync(ct);

        // ===== Danh mục =====
        var catErp = new Category { CategoryType = CategoryTypes.Course, Name = "Nghiệp vụ ERP" };
        var catTech = new Category { CategoryType = CategoryTypes.Course, Name = "Kỹ năng kỹ thuật" };
        var catDoc = new Category { CategoryType = CategoryTypes.Document, Name = "Quy trình nội bộ" };
        db.Categories.AddRange(catErp, catTech, catDoc);
        await db.SaveChangesAsync(ct);

        // ===== Kho tài liệu: 1 tài liệu, chỉ Phòng Triển khai xem được =====
        var doc = new Document
        {
            CategoryId = catDoc.CategoryId, Title = "Quy trình triển khai dự án ERP",
            Description = "Các bước khảo sát, cấu hình, đào tạo và nghiệm thu khi triển khai BRAVO ERP.",
            Keywords = "triển khai, quy trình, ERP", Visibility = Visibility.Restricted, Status = DocumentStatus.Published,
            CreatedBy = gvMinh.UserId,
        };
        db.Documents.Add(doc);
        await db.SaveChangesAsync(ct);
        var docV1 = new DocumentVersion
        {
            DocumentId = doc.DocumentId, VersionNo = 1, FilePath = "seed/quy-trinh-trien-khai.pdf",
            FileName = "Quy trình triển khai.pdf", MimeType = "application/pdf", FileSizeBytes = 245_760,
            Status = DocumentVersionStatus.Approved, UploadedBy = gvMinh.UserId, UploadedAt = now.AddDays(-20),
        };
        db.DocumentVersions.Add(docV1);
        await db.SaveChangesAsync(ct);
        doc.CurrentVersionId = docV1.DocumentVersionId;
        db.DocumentAccess.Add(new DocumentAccess { DocumentId = doc.DocumentId, DepartmentId = dTrienKhai.DepartmentId });
        await db.SaveChangesAsync(ct);

        // ===== Khóa đào tạo =====
        var pending = new List<(Module Module, LearningActivity[] Activities)>();
        void Pending(Module m, params LearningActivity[] acts) => pending.Add((m, acts));

        // ERP-101: Self-paced — video, tài liệu từ kho, quiz (tiên quyết: xem video)
        var erp = NewCourse("ERP-101", "Tổng quan BRAVO ERP", catErp, DeliveryModes.SelfPaced, 4m, 30);
        var erpM1 = new Module { Title = "Giới thiệu hệ thống", SortOrder = 1 };
        var erpM2 = new Module { Title = "Kiểm tra cuối khóa", SortOrder = 2 };
        erp.Versions[0].Modules.AddRange(new[] { erpM1, erpM2 });
        var erpVideo = Video("Video tổng quan các phân hệ", "seed/erp-tong-quan.mp4", 900, 1);
        var erpDoc = new LearningActivity
        {
            Title = "Đọc quy trình triển khai", ActivityType = ActivityTypes.Document, SortOrder = 2,
            DocumentVersionId = docV1.DocumentVersionId, RequireReadConfirm = true, EstimatedMinutes = 20,
        };
        Pending(erpM1, erpVideo, erpDoc);
        var erpQuiz = Quiz("Bài kiểm tra tổng quan", 80, 15, 3, 1);
        Pending(erpM2, erpQuiz);

        // SQL-101: Self-paced — video + quiz
        var sql = NewCourse("SQL-101", "SQL cơ bản", catTech, DeliveryModes.SelfPaced, 6m, 30);
        var sqlM1 = new Module { Title = "Truy vấn dữ liệu", SortOrder = 1 };
        sql.Versions[0].Modules.Add(sqlM1);
        var sqlVideo = Video("SELECT, WHERE, JOIN", "seed/sql-truy-van.mp4", 1200, 1);
        var sqlQuiz = Quiz("Kiểm tra SQL cơ bản", 80, 10, 3, 2);
        Pending(sqlM1, sqlVideo, sqlQuiz);

        // TK-201: Blended — video tự học, buổi thực hành, bài tập
        var tk = NewCourse("TK-201", "Triển khai phân hệ Kho", catErp, DeliveryModes.Blended, 12m, null);
        var tkM1 = new Module { Title = "Chuẩn bị trước buổi học", SortOrder = 1 };
        var tkM2 = new Module { Title = "Thực hành tại lớp", SortOrder = 2 };
        tk.Versions[0].Modules.AddRange(new[] { tkM1, tkM2 });
        var tkVideo = Video("Nghiệp vụ nhập – xuất kho", "seed/kho-nghiep-vu.mp4", 1500, 1);
        Pending(tkM1, tkVideo);
        var tkSession = new LearningActivity
        {
            Title = "Buổi thực hành cấu hình kho", ActivityType = ActivityTypes.Session, SortOrder = 1,
            Description = "Mang laptop đã cài BRAVO bản demo.", EstimatedMinutes = 180,
        };
        var tkAssign = new LearningActivity
        {
            Title = "Bài tập cấu hình kho cho khách hàng mẫu", ActivityType = ActivityTypes.Assignment, SortOrder = 2,
            Instructions = "Cấu hình danh mục kho, vật tư và lập 3 phiếu nhập; nộp tệp ảnh chụp màn hình dạng PDF.",
            PassScore = 70, DueOffsetDays = 7, AllowResubmit = true,
        };
        Pending(tkM2, tkSession, tkAssign);

        db.Courses.AddRange(erp, sql, tk);
        await db.SaveChangesAsync(ct); // lưu khóa, phiên bản, chương

        // Hoạt động cần CourseVersionId của chương (khóa ngoại kép) → thêm sau khi chương đã có Id
        foreach (var (module, activities) in pending)
            foreach (var a in activities)
            {
                a.CourseVersionId = module.CourseVersionId;
                module.Activities.Add(a);
            }
        await db.SaveChangesAsync(ct);
        erpQuiz.PrerequisiteActivityId = erpVideo.ActivityId; // tiên quyết cùng phiên bản (C-02)
        await db.SaveChangesAsync(ct);

        // Câu hỏi
        var sqlQ1 = Q(sqlQuiz, QuestionTypes.Single, "Mệnh đề nào dùng để lọc dòng?", 1, ("WHERE", true), ("ORDER BY", false), ("GROUP BY", false));
        var sqlQ2 = Q(sqlQuiz, QuestionTypes.Single, "INNER JOIN trả về…", 2, ("Các dòng khớp ở cả hai bảng", true), ("Mọi dòng bảng trái", false));
        db.Questions.AddRange(
            sqlQ1, sqlQ2,
            Q(erpQuiz, QuestionTypes.Single, "Phân hệ nào quản lý nhập – xuất – tồn?", 1, ("Kho", true), ("Tiền mặt", false), ("Nhân sự", false)),
            Q(erpQuiz, QuestionTypes.TrueFalse, "Một chứng từ đã khóa sổ vẫn có thể sửa tự do.", 2, ("Đúng", false), ("Sai", true)),
            Q(erpQuiz, QuestionTypes.Multiple, "Những phân hệ nào thuộc nhóm kế toán?", 3, ("Công nợ", true), ("Tổng hợp", true), ("Tuyển dụng", false)));

        // Phân công giảng viên nội dung
        db.InstructorAssignments.AddRange(
            new InstructorAssignment { UserId = gvLan.UserId, CourseId = erp.CourseId, IsPrimary = true, AssignedBy = qldt.UserId },
            new InstructorAssignment { UserId = gvLan.UserId, CourseId = sql.CourseId, IsPrimary = true, AssignedBy = qldt.UserId },
            new InstructorAssignment { UserId = gvMinh.UserId, CourseId = tk.CourseId, IsPrimary = true, AssignedBy = qldt.UserId });
        await db.SaveChangesAsync(ct);

        // ===== Lớp Blended + buổi học =====
        var tkVer = tk.Versions[0];
        var cls = new Class
        {
            CourseVersionId = tkVer.CourseVersionId, CourseId = tk.CourseId, Code = "TK-201-2027-01",
            Name = "Triển khai phân hệ Kho – Khóa 01/2027", StartDate = new DateOnly(2027, 1, 11),
            EndDate = new DateOnly(2027, 1, 22), Capacity = 20, Status = ClassStatus.Scheduled, ForumEnabled = true,
        };
        db.Classes.Add(cls);
        await db.SaveChangesAsync(ct);
        db.InstructorAssignments.Add(new InstructorAssignment { UserId = gvMinh.UserId, ClassId = cls.ClassId, IsPrimary = true, AssignedBy = qldt.UserId });
        db.ClassSessions.Add(new ClassSession
        {
            ClassId = cls.ClassId, CourseVersionId = tkVer.CourseVersionId, ActivityId = tkSession.ActivityId,
            InstructorId = gvMinh.UserId,
            StartTime = new DateTime(2027, 1, 13, 1, 30, 0, DateTimeKind.Utc), // 08:30 giờ VN
            EndTime = new DateTime(2027, 1, 13, 4, 30, 0, DateTimeKind.Utc),
            Location = "Phòng họp tầng 3", Preparation = "Cài sẵn BRAVO bản demo",
        });

        // ===== Chương trình đào tạo =====
        var path = new LearningPath
        {
            Code = "ONB-TK", Name = "Onboarding nhân viên triển khai", DefaultDurationDays = 45, Status = PathStatus.Active,
            Description = "Lộ trình hội nhập cho nhân viên mới của Phòng Triển khai.",
        };
        db.LearningPaths.Add(path);
        await db.SaveChangesAsync(ct);
        db.LearningPathCourses.AddRange(
            new LearningPathCourse { LearningPathId = path.LearningPathId, CourseId = erp.CourseId, SortOrder = 1 },
            new LearningPathCourse { LearningPathId = path.LearningPathId, CourseId = sql.CourseId, SortOrder = 2 });
        await db.SaveChangesAsync(ct);
        db.LearningPathCourses.Add(new LearningPathCourse
        {
            LearningPathId = path.LearningPathId, CourseId = tk.CourseId, SortOrder = 3, PrerequisiteCourseId = erp.CourseId,
        });

        // Mở tự đăng ký SQL-101 cho toàn công ty
        var erpVer = erp.Versions[0];
        var sqlVer = sql.Versions[0];
        db.TrainingAssignments.Add(new TrainingAssignment
        {
            BatchId = Guid.NewGuid(), Mode = AssignmentModes.Open, CourseVersionId = sqlVer.CourseVersionId,
            TargetType = TargetTypes.All_, TargetLabel = "Toàn công ty", OpenFrom = now.AddDays(-60), CreatedBy = qldt.UserId,
        });
        await db.SaveChangesAsync(ct);

        // nv.an đã tự học và Đạt SQL-101 từ trước khi được giao chương trình
        var anSql = new Enrollment
        {
            UserId = nvAn.UserId, CourseId = sql.CourseId, CourseVersionId = sqlVer.CourseVersionId,
            Source = EnrollmentSources.Self, EnrolledAt = now.AddDays(-40), StartedAt = now.AddDays(-40),
            Status = EnrollmentStatus.Completed, ProgressPercent = 100, CompletedAt = now.AddDays(-35), Result = EnrollmentResults.Passed,
        };
        db.Enrollments.Add(anSql);
        await db.SaveChangesAsync(ct);
        db.ActivityProgress.AddRange(
            new ActivityProgress { EnrollmentId = anSql.EnrollmentId, ActivityId = sqlVideo.ActivityId, CourseVersionId = sqlVer.CourseVersionId,
                Status = ProgressStatus.Completed, WatchedSeconds = 1200, LastPositionSec = 1200, LastAccessAt = now.AddDays(-38), CompletedAt = now.AddDays(-38) },
            new ActivityProgress { EnrollmentId = anSql.EnrollmentId, ActivityId = sqlQuiz.ActivityId, CourseVersionId = sqlVer.CourseVersionId,
                Status = ProgressStatus.Completed, BestScore = 100, LastAccessAt = now.AddDays(-35), CompletedAt = now.AddDays(-35) });
        db.QuizAttempts.Add(new QuizAttempt
        {
            EnrollmentId = anSql.EnrollmentId, ActivityId = sqlQuiz.ActivityId, CourseVersionId = sqlVer.CourseVersionId,
            AttemptNo = 1, StartedAt = now.AddDays(-35).AddMinutes(-8), SubmittedAt = now.AddDays(-35),
            AnswersJson = $$"""[{"questionId":{{sqlQ1.QuestionId}},"selected":["A"]},{"questionId":{{sqlQ2.QuestionId}},"selected":["A"]}]""", Score = 100, Status = AttemptStatus.Submitted,
        });

        // Giao chương trình cho nv.an và nv.binh (mỗi người một dòng, chung BatchId — S-09)
        var batch = Guid.NewGuid();
        var due = DateOnly.FromDateTime(now.AddDays(45));
        TrainingAssignment AssignPath(User u) => new()
        {
            BatchId = batch, Mode = AssignmentModes.Assign, LearningPathId = path.LearningPathId, TargetType = TargetTypes.User,
            TargetId = u.UserId, TargetLabel = "Phòng Triển khai", DueDate = due, CreatedBy = qldt.UserId,
        };
        var taAn = AssignPath(nvAn);
        var taBinh = AssignPath(nvBinh);
        db.TrainingAssignments.AddRange(taAn, taBinh);
        await db.SaveChangesAsync(ct);

        Enrollment Assigned(User u, Course c, CourseVersion v, TrainingAssignment ta, Class? k = null) => new()
        {
            UserId = u.UserId, CourseId = c.CourseId, CourseVersionId = v.CourseVersionId, ClassId = k?.ClassId,
            TrainingAssignmentId = ta.TrainingAssignmentId, Source = EnrollmentSources.Assigned, DueDate = due, EnrolledAt = now,
        };
        // nv.an: ERP-101 (T1, đang học), SQL-101 (T3 — công nhận, không tạo mới), TK-201 (T1, có lớp)
        var anErp = Assigned(nvAn, erp, erpVer, taAn);
        anErp.Status = EnrollmentStatus.InProgress;
        anErp.StartedAt = now;
        anErp.ProgressPercent = 33.33m;
        // nv.binh: cả 3 khóa đều T1
        db.Enrollments.AddRange(
            anErp,
            Assigned(nvAn, tk, tkVer, taAn, cls),
            Assigned(nvBinh, erp, erpVer, taBinh),
            Assigned(nvBinh, sql, sqlVer, taBinh),
            Assigned(nvBinh, tk, tkVer, taBinh, cls));
        cls.EnrolledCount = 2;
        // nv.chi tự đăng ký SQL-101
        db.Enrollments.Add(new Enrollment
        {
            UserId = nvChi.UserId, CourseId = sql.CourseId, CourseVersionId = sqlVer.CourseVersionId,
            Source = EnrollmentSources.Self, EnrolledAt = now.AddDays(-3), StartedAt = now.AddDays(-3),
            Status = EnrollmentStatus.InProgress, ProgressPercent = 50,
        });
        await db.SaveChangesAsync(ct);
        db.ActivityProgress.Add(new ActivityProgress
        {
            EnrollmentId = anErp.EnrollmentId, ActivityId = erpVideo.ActivityId, CourseVersionId = erpVer.CourseVersionId,
            Status = ProgressStatus.Completed, WatchedSeconds = 900, LastPositionSec = 900, LastAccessAt = now, CompletedAt = now,
        });

        // ===== Diễn đàn lớp =====
        var topic = new ForumPost
        {
            CourseId = tk.CourseId, ClassId = cls.ClassId, Title = "Cần cài bản BRAVO nào trước buổi thực hành?",
            Content = "Em cần cài bản demo nào để tham gia buổi ngày 13/01 ạ?", CreatedBy = nvAn.UserId,
        };
        db.ForumPosts.Add(topic);
        await db.SaveChangesAsync(ct);
        db.ForumPosts.Add(new ForumPost
        {
            CourseId = tk.CourseId, ClassId = cls.ClassId, ParentPostId = topic.PostId,
            Content = "Em tải bản demo mới nhất trong kho tài liệu nội bộ nhé.", CreatedBy = gvMinh.UserId,
        });

        // ===== Thông báo =====
        db.Notifications.AddRange(
            new Notification { UserId = nvAn.UserId, Type = "ASSIGNMENT", Title = "Bạn được giao chương trình Onboarding nhân viên triển khai",
                RefType = "LEARNING_PATH", RefId = path.LearningPathId, CreatedAt = now },
            new Notification { UserId = nvAn.UserId, Type = "SCHEDULE", Title = "Lịch học: Buổi thực hành cấu hình kho ngày 13/01/2027",
                RefType = "CLASS", RefId = cls.ClassId, CreatedAt = now },
            new Notification { UserId = nvBinh.UserId, Type = "ASSIGNMENT", Title = "Bạn được giao chương trình Onboarding nhân viên triển khai",
                RefType = "LEARNING_PATH", RefId = path.LearningPathId, CreatedAt = now });

        db.AuditLogs.Add(new AuditLog { Action = "SEED", EntityType = "Database", Note = "Khởi tạo dữ liệu mẫu", CreatedAt = now });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        // ---------- hàm dựng ----------
        Course NewCourse(string code, string name, Category cat, string mode, decimal hours, int? days)
        {
            var c = new Course
            {
                Code = code, Name = name, CategoryId = cat.CategoryId, DeliveryMode = mode,
                Description = $"Khóa đào tạo {name}.", Status = CourseStatus.Active, CreatedBy = qldt.UserId,
            };
            c.Versions.Add(new CourseVersion
            {
                VersionNo = 1, EstimatedHours = hours, DefaultCompletionDays = days,
                Status = VersionStatus.Published, PublishedAt = now.AddDays(-50),
            });
            return c;
        }

        static LearningActivity Video(string title, string path, int seconds, int order) => new()
        {
            Title = title, ActivityType = ActivityTypes.Video, SortOrder = order, ContentPath = path,
            VideoDurationSec = seconds, MinWatchPercent = 90, EstimatedMinutes = seconds / 60,
        };

        static LearningActivity Quiz(string title, decimal pass, int minutes, int attempts, int order) => new()
        {
            Title = title, ActivityType = ActivityTypes.Quiz, SortOrder = order, PassScore = pass,
            TimeLimitMinutes = minutes, MaxAttempts = attempts, EstimatedMinutes = minutes,
        };

        static Question Q(LearningActivity quiz, string type, string content, int order, params (string Text, bool Correct)[] options) => new()
        {
            ActivityId = quiz.ActivityId, QuestionType = type, Content = content, SortOrder = order,
            OptionsJson = System.Text.Json.JsonSerializer.Serialize(
                options.Select((o, i) => new { key = ((char)('A' + i)).ToString(), text = o.Text, isCorrect = o.Correct })),
        };
    }
}
