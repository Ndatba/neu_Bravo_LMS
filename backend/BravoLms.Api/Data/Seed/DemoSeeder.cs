using System.Text.Json;
using BravoLms.Api.Common;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Data.Seed;

/// <summary>
/// Dữ liệu trình diễn đầy đặn hơn <see cref="DevSeeder"/>: 9 khóa, 18 nhân viên, 5 lớp, sáu tháng ghi danh. Chạy bằng lệnh
/// <c>seed-demo</c>, chỉ ở Development, tách riêng để dữ liệu nền mà bộ kiểm thử dựa vào không đổi.
/// <para>Chỉ thêm, không xóa; sửa duy nhất mô tả còn trống của các khóa có sẵn. Chạy lại không thêm gì. Tên người là giả lập;
/// số liệu học tập là mô phỏng (hạt giống cố định) nhưng tuân đúng quy tắc hoàn thành, điểm và điểm danh của hệ thống.</para>
/// </summary>
public class DemoSeeder(AppDbContext db, IPasswordHasher<User> hasher, FileStorage storage, string contentDir)
{
    private readonly Random rnd = new(2026);
    private readonly DateTime now = Clock.UtcNowSeconds();
    private readonly Dictionary<int, List<LearningActivity>> activities = []; // theo CourseVersionId, đúng thứ tự học
    private readonly Dictionary<int, List<Question>> questions = [];          // theo ActivityId

    private record Content(Dictionary<string, string> Categories, Dictionary<string, string> Descriptions, CourseSpec[] Courses, DocSpec[] Documents);
    private record CourseSpec(string Code, string Name, string Category, string Mode, decimal Hours, int? Days, string Teacher, bool Pending,
        string Description, string Objectives, string Audience, ModuleSpec[] Modules);
    private record ModuleSpec(string Title, ActivitySpec[] Activities);
    private record ActivitySpec(string Type, string Title, string? Doc, bool Library, int? Minutes, string? Description,
        decimal? Pass, int? Due, string? Instructions, JsonElement[][]? Questions);
    private record DocSpec(string File, string Title, string? Keywords, string? Summary, bool Library, bool Pending);

    /// <summary>Trả câu mô tả kết quả để in ra cửa sổ lệnh.</summary>
    public async Task<string> RunAsync(CancellationToken ct = default)
    {
        var spec = JsonSerializer.Deserialize<Content>(await File.ReadAllTextAsync(Path.Combine(contentDir, "noi-dung.json"), ct),
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var codes = spec.Courses.Select(c => c.Code).ToArray();
        var users = await db.Users.ToDictionaryAsync(u => u.Username, ct);
        if (!users.TryGetValue("qldt", out var manager) || !users.ContainsKey("gv.lan") || !users.ContainsKey("gv.minh"))
            return "Chưa có dữ liệu mẫu nền. Chạy API một lần ở Development rồi thử lại.";
        if (await db.Courses.AnyAsync(c => codes.Contains(c.Code), ct))
        {
            var n = await AddHireDatesAsync(ct);
            return "Dữ liệu trình diễn đã có (hoặc trùng mã khóa), không thêm khóa đào tạo."
                   + (n > 0 ? $" Đã bổ sung ngày vào làm và nhân viên mới: {n} tài khoản." : "");
        }

        foreach (var d in spec.Documents)
            await storage.EnsureAsync(PathOf(d.File), await File.ReadAllBytesAsync(Path.Combine(contentDir, d.File + ".pdf"), ct), ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (var (code, text) in spec.Descriptions)
        {
            // Mô tả người dùng đã tự viết thì giữ nguyên
            var c = await db.Courses.SingleOrDefaultAsync(x => x.Code == code, ct);
            if (c is not null && (string.IsNullOrWhiteSpace(c.Description) 
                || c.Description == $"Khóa đào tạo {c.Name}." || c.Description == $"Khóa học {c.Name}.")) c.Description = text;
        }

        var staff = await AddStaffAsync(users, ct);
        var docs = await AddDocumentsAsync(spec, users["gv.minh"], manager, ct);
        var courses = await AddCoursesAsync(spec, users, manager, docs, ct);
        await LoadPublishedAsync(ct);
        var learners = staff.Concat(new[] { "nv.binh", "nv.chi" }.Where(users.ContainsKey).Select(n => users[n])).ToList();

        await AddSelfPacedHistoryAsync(courses, learners, users, manager, ct);
        await AddPathAsync(courses, staff.TakeLast(6).ToList(), manager, ct);
        await AddClassesAsync(courses, learners, users, manager, ct);
        AddForum(courses, staff, users);
        await AddHireDatesAsync(ct);
        db.AuditLogs.Add(new AuditLog { Action = "SEED", EntityType = "Database", Note = "Thêm dữ liệu trình diễn", CreatedAt = now });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return $"Đã thêm {courses.Count} khóa đào tạo, {staff.Count} nhân viên, {docs.Count} tài liệu và lịch sử học tập mô phỏng.";
    }

    private static string PathOf(string file) => $"seed/demo/{file}.pdf";

    // ───────── Tổ chức ─────────

    private async Task<List<User>> AddStaffAsync(Dictionary<string, User> users, CancellationToken ct)
    {
        async Task<Department> Dept(string code, string name) =>
            await db.Departments.SingleOrDefaultAsync(d => d.Code == code, ct) ?? db.Departments.Add(new Department { Code = code, Name = name }).Entity;
        Department tk = await Dept("PTK", "Phòng Triển khai"), lt = await Dept("PLT", "Phòng Lập trình"), kd = await Dept("PKD", "Phòng Kinh doanh"),
            cs = await Dept("PCS", "Phòng Chăm sóc khách hàng"), kt = await Dept("PKT", "Phòng Kế toán");
        await db.SaveChangesAsync(ct);
        var position = await db.Positions.Where(p => p.Code == "NV").Select(p => (int?)p.PositionId).SingleOrDefaultAsync(ct);

        (string Username, string Name, Department Dept)[] people =
        [
            ("nv.duc", "Trịnh Minh Đức", tk), ("nv.ha", "Vũ Ngọc Hà", tk), ("nv.khoa", "Bùi Đăng Khoa", tk), ("nv.linh", "Nguyễn Khánh Linh", tk),
            ("nv.long", "Đặng Hoàng Long", lt), ("nv.mai", "Phan Thanh Mai", lt), ("nv.nam", "Lý Hải Nam", lt), ("nv.phuc", "Trần Gia Phúc", lt),
            ("nv.quyen", "Hồ Lệ Quyên", kd), ("nv.son", "Ngô Thái Sơn", kd), ("nv.thao", "Dương Phương Thảo", kd), ("nv.tung", "Cao Thanh Tùng", kd),
            ("nv.uyen", "Mai Tú Uyên", cs), ("nv.viet", "Đinh Quốc Việt", cs), ("nv.yen", "Lâm Hải Yến", cs),
            ("nv.giang", "Tạ Hương Giang", kt), ("nv.hung", "Phùng Mạnh Hùng", kt), ("nv.nga", "Châu Thúy Nga", kt),
        ];
        var added = new List<User>();
        for (var i = 0; i < people.Length; i++)
        {
            var (username, name, dept) = people[i];
            if (users.ContainsKey(username)) continue;
            var u = new User
            {
                EmployeeCode = $"BR1{i + 1:000}", Username = username, FullName = name, Email = $"{username}@bravo.test", DepartmentId = dept.DepartmentId,
                PositionId = position, PasswordChangedAt = now.AddDays(-60), LastLoginAt = now.AddDays(-rnd.Next(1, 12)),
                Roles = [new UserRole { RoleCode = RoleCodes.Employee, GrantedAt = now }],
            };
            u.PasswordHash = hasher.HashPassword(u, DevSeeder.DemoPassword);
            added.Add(u);
        }
        db.Users.AddRange(added);
        await db.SaveChangesAsync(ct);
        return added;
    }

    private static readonly string[] SampleUsers =
        ("admin qldt gv.lan gv.minh nv.an nv.binh nv.chi nv.duc nv.ha nv.khoa nv.linh nv.long nv.mai nv.nam nv.phuc nv.quyen nv.son nv.thao nv.tung "
         + "nv.uyen nv.viet nv.yen nv.giang nv.hung nv.nga").Split(' ');

    /// <summary>
    /// Điền ngày vào làm cho tài khoản mẫu còn trống (không sửa ngày đã khai, không đụng tài khoản người dùng tự tạo) và thêm hai nhân viên mới
    /// chưa học gì, để thử bộ lọc nhân viên mới khi giao học. Trả số tài khoản đã thêm hoặc sửa.
    /// </summary>
    private async Task<int> AddHireDatesAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(now);
        var blanks = await db.Users.Where(u => u.HireDate == null && SampleUsers.Contains(u.Username)).OrderBy(u => u.UserId).ToListAsync(ct);
        foreach (var u in blanks) u.HireDate = today.AddDays(-400 - u.UserId * 37 % 900);

        var count = blanks.Count;
        (string Code, string Username, string Name, string Dept, int Days)[] newcomers =
            [("BR1901", "nv.oanh", "Võ Kim Oanh", "PTK", 10), ("BR1902", "nv.tien", "Lương Minh Tiến", "PLT", 25)];
        foreach (var (code, username, name, deptCode, days) in newcomers)
        {
            var dept = await db.Departments.SingleOrDefaultAsync(d => d.Code == deptCode, ct);
            if (dept is null || await db.Users.AnyAsync(u => u.Username == username || u.EmployeeCode == code, ct)) continue;
            var u = new User
            {
                EmployeeCode = code, Username = username, FullName = name, Email = $"{username}@bravo.test", DepartmentId = dept.DepartmentId,
                PositionId = await db.Positions.Where(p => p.Code == "NV").Select(p => (int?)p.PositionId).SingleOrDefaultAsync(ct),
                HireDate = today.AddDays(-days), PasswordChangedAt = now.AddDays(-days),
                Roles = [new UserRole { RoleCode = RoleCodes.Employee, GrantedAt = now }],
            };
            u.PasswordHash = hasher.HashPassword(u, DevSeeder.DemoPassword);
            db.Users.Add(u);
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // ───────── Tài liệu, khóa đào tạo ─────────

    private async Task<Category> CategoryAsync(string type, string name, CancellationToken ct)
    {
        var c = await db.Categories.FirstOrDefaultAsync(x => x.CategoryType == type && x.Name == name, ct);
        if (c is not null) return c;
        c = db.Categories.Add(new Category { CategoryType = type, Name = name }).Entity;
        await db.SaveChangesAsync(ct);
        return c;
    }

    /// <summary>Tài liệu đưa vào kho; trả phiên bản hiện hành theo tên tệp để hoạt động của khóa đào tạo dùng lại.</summary>
    private async Task<Dictionary<string, DocumentVersion>> AddDocumentsAsync(Content spec, User author, User manager, CancellationToken ct)
    {
        var inCourses = spec.Courses.SelectMany(c => c.Modules).SelectMany(m => m.Activities).Where(a => a.Library).Select(a => a.Doc).ToHashSet();
        var category = await CategoryAsync(CategoryTypes.Document, "Sổ tay và biểu mẫu", ct);
        var result = new Dictionary<string, DocumentVersion>();
        foreach (var d in spec.Documents.Where(d => d.Library || inCourses.Contains(d.File)))
        {
            var doc = new Document
            {
                CategoryId = category.CategoryId, Title = d.Title, Description = d.Summary, Keywords = d.Keywords, CreatedBy = author.UserId,
                Status = d.Pending ? DocumentStatus.Pending : DocumentStatus.Published,
            };
            db.Documents.Add(doc);
            await db.SaveChangesAsync(ct);
            var v = new DocumentVersion
            {
                DocumentId = doc.DocumentId, VersionNo = 1, FilePath = PathOf(d.File), FileName = $"{d.Title}.pdf", MimeType = "application/pdf",
                FileSizeBytes = new FileInfo(storage.Resolve(PathOf(d.File))).Length, UploadedBy = author.UserId, UploadedAt = now.AddDays(d.Pending ? -1 : -190),
                Status = d.Pending ? DocumentVersionStatus.Pending : DocumentVersionStatus.Approved,
            };
            db.DocumentVersions.Add(v);
            await db.SaveChangesAsync(ct);
            if (d.Pending) Audit("DOC_SUBMIT", "Document", doc.DocumentId, $"{d.Title} v1", author, now.AddDays(-1));
            else
            {
                doc.CurrentVersionId = v.DocumentVersionId;
                Audit("DOC_APPROVE", "Document", doc.DocumentId, $"{d.Title} v1", manager, now.AddDays(-188));
            }
            result[d.File] = v;
        }
        await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<Dictionary<string, Course>> AddCoursesAsync(Content spec, Dictionary<string, User> users, User manager,
        Dictionary<string, DocumentVersion> docs, CancellationToken ct)
    {
        var result = new Dictionary<string, Course>();
        foreach (var s in spec.Courses)
        {
            var teacher = users[s.Teacher];
            var course = new Course
            {
                Code = s.Code, Name = s.Name, CategoryId = (await CategoryAsync(CategoryTypes.Course, spec.Categories[s.Category], ct)).CategoryId,
                DeliveryMode = s.Mode, Description = s.Description, Objectives = s.Objectives, TargetAudience = s.Audience, CreatedBy = manager.UserId,
            };
            var version = new CourseVersion
            {
                VersionNo = 1, EstimatedHours = s.Hours, DefaultCompletionDays = s.Days,
                Status = s.Pending ? VersionStatus.Pending : VersionStatus.Published, PublishedAt = s.Pending ? null : now.AddDays(-185),
            };
            course.Versions.Add(version);
            version.Modules.AddRange(s.Modules.Select((m, i) => new Module { Title = m.Title, SortOrder = i + 1 }));
            db.Courses.Add(course);
            await db.SaveChangesAsync(ct);

            // Hoạt động cần CourseVersionId của chương (khóa ngoại kép) nên thêm sau khi chương đã có Id
            foreach (var (m, module) in s.Modules.Zip(version.Modules))
                for (var i = 0; i < m.Activities.Length; i++)
                {
                    var a = m.Activities[i];
                    var act = new LearningActivity
                    {
                        ModuleId = module.ModuleId, CourseVersionId = version.CourseVersionId, Title = a.Title, Description = a.Description,
                        ActivityType = a.Type, SortOrder = i + 1, EstimatedMinutes = a.Minutes,
                    };
                    switch (a.Type)
                    {
                        case ActivityTypes.Document:
                            act.RequireReadConfirm = true;
                            if (a.Library) act.DocumentVersionId = docs[a.Doc!].DocumentVersionId;
                            else act.ContentPath = PathOf(a.Doc!);
                            break;
                        case ActivityTypes.Quiz:
                            (act.PassScore, act.TimeLimitMinutes, act.MaxAttempts) = (80, a.Minutes, 3);
                            break;
                        case ActivityTypes.Assignment:
                            (act.PassScore, act.Instructions, act.DueOffsetDays, act.AllowResubmit) = (a.Pass, a.Instructions, a.Due, true);
                            break;
                    }
                    db.LearningActivities.Add(act);
                    await db.SaveChangesAsync(ct);
                    db.Questions.AddRange((a.Questions ?? []).Select((q, n) => new Question
                    {
                        ActivityId = act.ActivityId, QuestionType = q[0].GetString()!, Content = q[1].GetString()!, SortOrder = n + 1,
                        OptionsJson = JsonSerializer.Serialize(q.Skip(2).Select((o, k) =>
                            new { key = ((char)('A' + k)).ToString(), text = o[0].GetString(), isCorrect = o[1].GetBoolean() })),
                    }));
                }
            db.InstructorAssignments.Add(new InstructorAssignment { UserId = teacher.UserId, CourseId = course.CourseId, IsPrimary = true, AssignedBy = manager.UserId });
            if (s.Pending) Audit("VERSION_SUBMIT", "CourseVersion", version.CourseVersionId, $"{s.Code} v1", teacher, now.AddDays(-2));
            else Audit("VERSION_PUBLISH", "CourseVersion", version.CourseVersionId, $"{s.Code} v1", manager, now.AddDays(-185));
            await db.SaveChangesAsync(ct);
            result[s.Code] = course;
        }
        return result;
    }

    private async Task LoadPublishedAsync(CancellationToken ct)
    {
        var rows = await (from v in db.CourseVersions
                          where v.Status == VersionStatus.Published
                          join m in db.Modules on v.CourseVersionId equals m.CourseVersionId
                          join a in db.LearningActivities on m.ModuleId equals a.ModuleId
                          orderby m.SortOrder, a.SortOrder
                          select a).ToListAsync(ct);
        foreach (var g in rows.GroupBy(a => a.CourseVersionId)) activities[g.Key] = g.ToList();
        foreach (var g in (await db.Questions.OrderBy(q => q.SortOrder).ToListAsync(ct)).GroupBy(q => q.ActivityId)) questions[g.Key] = g.ToList();
    }

    // ───────── Lịch sử học Self-paced ─────────

    private async Task AddSelfPacedHistoryAsync(Dictionary<string, Course> courses, List<User> learners, Dictionary<string, User> users, User manager, CancellationToken ct)
    {
        foreach (var code in new[] { "ATTT-101", "GIT-101", "KNM-102", "KT-301" })
            db.TrainingAssignments.Add(new TrainingAssignment
            {
                BatchId = Guid.NewGuid(), Mode = AssignmentModes.Open, CourseVersionId = VersionOf(courses[code]), TargetType = TargetTypes.All_,
                TargetLabel = "Toàn công ty", OpenFrom = now.AddDays(-184), CreatedBy = manager.UserId,
            });

        // An toàn thông tin: giao cả công ty theo hai đợt; phần lớn đã xong, vài người quá hạn
        await AssignedBatchAsync(courses["ATTT-101"], learners.Take(11).ToList(), manager, 120, 30, [.. Enumerable.Repeat(1.0, 10), 0.5], ct);
        await AssignedBatchAsync(courses["ATTT-101"], learners.Skip(11).ToList(), manager, 24, 14, [1, 1, 1, 1, 1, 0.5, 1, 0, 1], ct);
        await AssignedBatchAsync(courses["ERP-202"], learners.Skip(8).Take(7).ToList(), manager, 75, 30, [1, 1, 1, 0.5, 1, 1, 1], ct);
        await AssignedBatchAsync(courses["ERP-201"], learners.Skip(13).Take(5).ToList(), manager, 18, 35, [1, 0.5, 0.5, 0, 1], ct);

        // Tự đăng ký rải đều trong sáu tháng
        foreach (var (code, count) in new[] { ("GIT-101", 10), ("KNM-102", 13), ("KT-301", 7) })
            foreach (var u in learners.OrderBy(_ => rnd.Next()).Take(count).ToList())
            {
                var start = rnd.Next(4, 170);
                await EnrollAsync(u, courses[code], null, start, null, start > 28 ? (rnd.NextDouble() < 0.85 ? 1 : 0.5) : rnd.NextDouble() < 0.45 ? 1 : 0.5, ct);
            }

        // nv.an là tài khoản hay dùng để trình diễn: đã xong hai khóa, một khóa đang học dở
        if (users.TryGetValue("nv.an", out var an))
        {
            await EnrollAsync(an, courses["ATTT-101"], null, 95, null, 1, ct);
            await EnrollAsync(an, courses["KNM-102"], null, 50, null, 1, ct);
            await EnrollAsync(an, courses["GIT-101"], null, 6, null, 0.5, ct);
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Một đợt giao: mỗi người một dòng chung BatchId (S-09). <paramref name="progress"/>: 1 = hoàn thành, 0 = chưa bắt đầu.</summary>
    private async Task AssignedBatchAsync(Course course, List<User> people, User manager, int daysAgo, int dueDays, double[] progress, CancellationToken ct)
    {
        var batch = Guid.NewGuid();
        var due = VnDate(now.AddDays(dueDays - daysAgo));
        for (var i = 0; i < people.Count; i++)
        {
            var ta = new TrainingAssignment
            {
                BatchId = batch, Mode = AssignmentModes.Assign, CourseVersionId = VersionOf(course), TargetType = TargetTypes.User, TargetId = people[i].UserId,
                TargetLabel = $"{people.Count} nhân viên", DueDate = due, CreatedBy = manager.UserId,
            };
            db.TrainingAssignments.Add(ta);
            await db.SaveChangesAsync(ct);
            await EnrollAsync(people[i], course, ta, daysAgo, due, i < progress.Length ? progress[i] : 1, ct);
        }
    }

    private static int VersionOf(Course c) => c.Versions.Single(v => v.Status == VersionStatus.Published).CourseVersionId;
    private static DateOnly VnDate(DateTime utc) => DateOnly.FromDateTime(utc.AddHours(7));

    /// <summary>Ghi danh cùng tiến độ: hoàn thành hết, làm dở phần đầu, hoặc chưa bắt đầu.</summary>
    private async Task<Enrollment> EnrollAsync(User u, Course course, TrainingAssignment? ta, int daysAgo, DateOnly? due, double progress, CancellationToken ct)
    {
        var at = now.AddDays(-daysAgo).AddMinutes(-rnd.Next(0, 300));
        var e = new Enrollment
        {
            UserId = u.UserId, CourseId = course.CourseId, CourseVersionId = VersionOf(course), TrainingAssignmentId = ta?.TrainingAssignmentId,
            Source = ta is null ? EnrollmentSources.Self : EnrollmentSources.Assigned, EnrolledAt = at, DueDate = due,
        };
        db.Enrollments.Add(e);
        await db.SaveChangesAsync(ct);
        if (progress <= 0) return e;
        var acts = activities[e.CourseVersionId];
        var take = progress >= 1 ? acts.Count : Math.Max(1, (int)(acts.Count * progress));
        var t = at.AddHours(rnd.Next(2, 30));
        e.StartedAt = t;
        var gapHours = Math.Min(90, Math.Max(1, (int)((now - t).TotalHours / (take + 1))));
        foreach (var a in acts.Take(take))
        {
            Complete(e, a, t);
            t = t.AddHours(rnd.Next(Math.Max(1, gapHours / 3), gapHours + 1));
        }
        Recompute(e);
        return e;
    }

    private void Complete(Enrollment e, LearningActivity a, DateTime at, decimal? score = null)
    {
        if (at > now) at = now.AddMinutes(-5);
        var p = new ActivityProgress
        {
            EnrollmentId = e.EnrollmentId, ActivityId = a.ActivityId, CourseVersionId = e.CourseVersionId, Status = ProgressStatus.Completed,
            LastAccessAt = at, CompletedAt = at, BestScore = score,
        };
        if (a.ActivityType == ActivityTypes.Video) p.WatchedSeconds = p.LastPositionSec = a.VideoDurationSec;
        if (a.ActivityType == ActivityTypes.Document && a.RequireReadConfirm) p.ReadConfirmedAt = at;
        if (a.ActivityType == ActivityTypes.Quiz) p.BestScore = AddAttempts(e, a, at);
        db.ActivityProgress.Add(p);
    }

    /// <summary>Lần cuối luôn đạt; khoảng một phần tư có một lần chưa đạt trước đó. Điểm tính từ chính các đáp án lưu lại.</summary>
    private decimal AddAttempts(Enrollment e, LearningActivity quiz, DateTime at)
    {
        var list = questions[quiz.ActivityId];
        var allowedWrong = (int)Math.Floor(list.Count * (100 - (quiz.PassScore ?? 0)) / 100);
        var wrongs = rnd.NextDouble() < 0.25 ? new[] { allowedWrong + 1, rnd.Next(0, allowedWrong + 1) } : [rnd.Next(0, allowedWrong + 1)];
        var best = 0m;
        for (var n = 0; n < wrongs.Length; n++)
        {
            var miss = list.OrderBy(_ => rnd.Next()).Take(wrongs[n]).Select(q => q.QuestionId).ToHashSet();
            var answers = list.Select(q =>
            {
                var options = JsonSerializer.Deserialize<JsonElement[]>(q.OptionsJson)!;
                var wrong = miss.Contains(q.QuestionId);
                // Câu sai: chọn đúng một phương án sai
                var picked = options.Where(o => o.GetProperty("isCorrect").GetBoolean() != wrong).Select(o => o.GetProperty("key").GetString()!);
                return new { questionId = q.QuestionId, selected = (wrong ? picked.Take(1) : picked).ToArray() };
            }).ToArray();
            var score = Math.Round((list.Count - miss.Count) * 100m / list.Count, 2);
            var end = at.AddMinutes((n - wrongs.Length + 1) * 45);
            db.QuizAttempts.Add(new QuizAttempt
            {
                EnrollmentId = e.EnrollmentId, ActivityId = quiz.ActivityId, CourseVersionId = e.CourseVersionId, AttemptNo = n + 1,
                StartedAt = end.AddMinutes(-rnd.Next(3, Math.Max(4, quiz.TimeLimitMinutes ?? 10))), SubmittedAt = end,
                AnswersJson = JsonSerializer.Serialize(answers), Score = score, Status = AttemptStatus.Submitted,
            });
            best = Math.Max(best, score);
        }
        return best;
    }

    /// <summary>Cùng quy tắc với <c>LearningService.RecomputeAsync</c>: tiến độ theo hoạt động bắt buộc, xong hết thì hoàn thành.</summary>
    private void Recompute(Enrollment e)
    {
        var acts = activities[e.CourseVersionId];
        var facts = acts.Select(a => new ActivityFacts(a.ActivityId, a.ActivityType, a.IsRequired, a.PrerequisiteActivityId, a.Title)).ToList();
        var done = db.ActivityProgress.Local.Where(p => p.EnrollmentId == e.EnrollmentId && p.Status == ProgressStatus.Completed).ToList();
        var ids = done.Select(p => p.ActivityId).ToHashSet();
        e.ProgressPercent = LearningRules.ProgressPercent(facts, ids);
        e.Status = EnrollmentStatus.InProgress;
        if (!LearningRules.CourseCompleted(facts, ids)) return;
        var scores = done.Where(p => p.BestScore is not null && acts.Any(a => a.IsRequired && a.ActivityId == p.ActivityId)).Select(p => p.BestScore!.Value).ToList();
        (e.Status, e.Result) = (EnrollmentStatus.Completed, EnrollmentResults.Passed);
        e.CompletedAt = done.Max(p => p.CompletedAt);
        e.FinalScore = scores.Count > 0 ? Math.Round(scores.Average(), 2) : null;
    }

    // ───────── Chương trình ─────────

    private async Task AddPathAsync(Dictionary<string, Course> courses, List<User> people, User manager, CancellationToken ct)
    {
        var path = new LearningPath
        {
            Code = "HN-CHUNG", Name = "Hội nhập nhân viên mới", DefaultDurationDays = 30, Status = PathStatus.Active, CreatedBy = manager.UserId,
            Description = "Những điều mọi nhân viên mới cần biết trong tháng đầu, không phân biệt phòng ban.",
        };
        db.LearningPaths.Add(path);
        await db.SaveChangesAsync(ct);
        var erp101 = await db.Courses.Include(c => c.Versions).SingleOrDefaultAsync(c => c.Code == "ERP-101", ct);
        db.LearningPathCourses.Add(new LearningPathCourse { LearningPathId = path.LearningPathId, CourseId = courses["ATTT-101"].CourseId, SortOrder = 1 });
        if (erp101 is not null) db.LearningPathCourses.Add(new LearningPathCourse { LearningPathId = path.LearningPathId, CourseId = erp101.CourseId, SortOrder = 2 });
        db.LearningPathCourses.Add(new LearningPathCourse { LearningPathId = path.LearningPathId, CourseId = courses["KNM-102"].CourseId, SortOrder = 3, IsRequired = false });

        var batch = Guid.NewGuid();
        var due = VnDate(now.AddDays(18));
        for (var i = 0; i < people.Count; i++)
        {
            var ta = new TrainingAssignment
            {
                BatchId = batch, Mode = AssignmentModes.Assign, LearningPathId = path.LearningPathId, TargetType = TargetTypes.User, TargetId = people[i].UserId,
                TargetLabel = $"{people.Count} nhân viên", DueDate = due, CreatedBy = manager.UserId,
            };
            db.TrainingAssignments.Add(ta);
            await db.SaveChangesAsync(ct);
            if (erp101 is not null && erp101.Versions.Any(v => v.Status == VersionStatus.Published)
                && !await db.Enrollments.AnyAsync(e => e.UserId == people[i].UserId && e.CourseId == erp101.CourseId, ct))
                await EnrollAsync(people[i], erp101, ta, 12, due, new[] { 1, 0.67, 1, 0.34, 1, 0 }[i % 6], ct);
            // Khóa còn lại của chương trình: ai chưa từng học thì có ghi danh mới (T1)
            if (!await db.Enrollments.AnyAsync(e => e.UserId == people[i].UserId && e.CourseId == courses["KNM-102"].CourseId, ct))
                await EnrollAsync(people[i], courses["KNM-102"], ta, 12, due, 0, ct);
        }
        await db.SaveChangesAsync(ct);
    }

    // ───────── Lớp Blended ─────────

    private async Task AddClassesAsync(Dictionary<string, Course> courses, List<User> learners, Dictionary<string, User> users, User manager, CancellationToken ct)
    {
        User lan = users["gv.lan"], minh = users["gv.minh"];
        var knm = courses["KNM-101"];
        var tk = courses["TK-202"];
        // Lớp 1: đã kết thúc và chốt, 2 người không đạt. Lớp 2: hết lịch, chờ chốt. Lớp 3: đang học, có bài chờ chấm, buổi kế tiếp tuần này
        await ClassAsync(knm, "KNM-101-01", "Giao tiếp với khách hàng – Đợt 1", lan, learners.Take(8).ToList(), [-78, -71], ClassStatus.Completed, manager, failed: 2, finalize: true, ct: ct);
        await ClassAsync(knm, "KNM-101-02", "Giao tiếp với khách hàng – Đợt 2", minh, learners.Skip(8).Take(6).ToList(), [-25, -18], ClassStatus.Completed, manager, failed: 1, finalize: false, ct: ct);
        var third = learners.Skip(14).ToList();
        if (users.TryGetValue("nv.an", out var an)) third.Add(an);
        await ClassAsync(knm, "KNM-101-03", "Giao tiếp với khách hàng – Đợt 3", lan, third, [-4, 4], ClassStatus.InProgress, manager, ct: ct);
        // Lớp sắp khai giảng đang mở đăng ký và một lớp nháp
        var upcoming = await ClassAsync(tk, "TK-202-01", "Khảo sát và phân tích yêu cầu – Đợt 1", minh, learners.Take(5).ToList(), [9], ClassStatus.Scheduled, manager, ct: ct);
        db.TrainingAssignments.Add(new TrainingAssignment
        {
            BatchId = Guid.NewGuid(), Mode = AssignmentModes.Open, ClassId = upcoming.ClassId, TargetType = TargetTypes.All_, TargetLabel = "Toàn công ty",
            OpenFrom = now.AddDays(-5), OpenUntil = now.AddDays(7), CreatedBy = manager.UserId,
        });
        await ClassAsync(tk, "TK-202-02", "Khảo sát và phân tích yêu cầu – Đợt 2", lan, [], [38], ClassStatus.Draft, manager, ct: ct);
        await db.SaveChangesAsync(ct);
    }

    private async Task<Class> ClassAsync(Course course, string code, string name, User teacher, List<User> people, int[] days, string status, User manager,
        int failed = 0, bool finalize = false, CancellationToken ct = default)
    {
        var vid = VersionOf(course);
        var acts = activities[vid];
        var starts = days.Select(d => Workday(VnDate(now).AddDays(d)).ToDateTime(new TimeOnly(1, 30), DateTimeKind.Utc)).ToList(); // 08:30 giờ VN
        var cls = new Class
        {
            CourseVersionId = vid, CourseId = course.CourseId, Code = code, Name = name, StartDate = VnDate(starts[0]), EndDate = VnDate(starts[^1]).AddDays(3),
            Capacity = 20, EnrolledCount = people.Count, Status = status, ForumEnabled = true, CreatedBy = manager.UserId,
        };
        db.Classes.Add(cls);
        await db.SaveChangesAsync(ct);
        db.InstructorAssignments.Add(new InstructorAssignment { UserId = teacher.UserId, ClassId = cls.ClassId, IsPrimary = true, AssignedBy = manager.UserId });
        var sessions = acts.Where(a => a.ActivityType == ActivityTypes.Session).Zip(starts, (a, s) => new ClassSession
        {
            ClassId = cls.ClassId, CourseVersionId = vid, ActivityId = a.ActivityId, InstructorId = teacher.UserId, StartTime = s, EndTime = s.AddHours(3),
            Location = "Phòng họp tầng 3", Preparation = a.Description, Status = s.AddHours(3) < now ? SessionStatus.Done : SessionStatus.Planned,
        }).ToList();
        db.ClassSessions.AddRange(sessions);
        await db.SaveChangesAsync(ct);

        var enrolledAgo = Math.Max(1, -days[0] + 10);
        var batch = Guid.NewGuid();
        var passed = new List<int>();
        var failedIds = new List<int>();
        for (var i = 0; i < people.Count; i++)
        {
            var ta = new TrainingAssignment
            {
                BatchId = batch, Mode = AssignmentModes.Assign, ClassId = cls.ClassId, TargetType = TargetTypes.User, TargetId = people[i].UserId,
                TargetLabel = $"{people.Count} nhân viên", DueDate = cls.EndDate, CreatedBy = manager.UserId,
            };
            db.TrainingAssignments.Add(ta);
            await db.SaveChangesAsync(ct);
            var e = new Enrollment
            {
                UserId = people[i].UserId, CourseId = course.CourseId, CourseVersionId = vid, ClassId = cls.ClassId, TrainingAssignmentId = ta.TrainingAssignmentId,
                Source = EnrollmentSources.Assigned, EnrolledAt = now.AddDays(-enrolledAgo), DueDate = cls.EndDate,
            };
            db.Enrollments.Add(e);
            await db.SaveChangesAsync(ct);
            var fails = i >= people.Count - failed;

            foreach (var a in acts.Where(a => a.ActivityType == ActivityTypes.Document))
                if (status != ClassStatus.Scheduled || i % 2 == 0) Complete(e, a, now.AddDays(-enrolledAgo + 1).AddHours(i));
            foreach (var s in sessions.Where(s => s.Status == SessionStatus.Done))
            {
                var mark = fails && s == sessions[^1] ? AttendanceStatus.Absent : AttendanceStatus.Present;
                db.Attendances.Add(new Attendance
                {
                    SessionId = s.SessionId, EnrollmentId = e.EnrollmentId, ClassId = cls.ClassId, Status = mark, RecordedBy = teacher.UserId, RecordedAt = s.EndTime,
                    Note = mark == AttendanceStatus.Present && i % 5 == 3 ? "Đi muộn" : null,
                });
                if (mark != AttendanceStatus.Absent) Complete(e, acts.Single(a => a.ActivityId == s.ActivityId), s.EndTime);
            }
            if (acts.SingleOrDefault(a => a.ActivityType == ActivityTypes.Assignment) is { } task && !fails
                && (status == ClassStatus.Completed || (status == ClassStatus.InProgress && i < 3)))
                Submit(e, task, teacher, sessions.Last(s => s.Status == SessionStatus.Done).EndTime.AddDays(1).AddHours(i), graded: status == ClassStatus.Completed);

            if (db.ActivityProgress.Local.Any(p => p.EnrollmentId == e.EnrollmentId))
            {
                e.StartedAt = db.ActivityProgress.Local.Where(p => p.EnrollmentId == e.EnrollmentId).Min(p => p.LastAccessAt);
                Recompute(e);
            }
            if (fails && finalize)
                (e.Status, e.Result, e.FinalizedBy, e.FinalizedAt) = (EnrollmentStatus.Closed, EnrollmentResults.Failed, manager.UserId, sessions[^1].EndTime.AddDays(5));
            (e.Status == EnrollmentStatus.Completed ? passed : failedIds).Add(e.EnrollmentId);
        }
        if (finalize)
            Audit("CLASS_FINALIZE", "Class", cls.ClassId, $"Đạt {passed.Count}, chưa đạt {failedIds.Count}", manager, sessions[^1].EndTime.AddDays(5));
        await db.SaveChangesAsync(ct);
        return cls;
    }

    private void Submit(Enrollment e, LearningActivity task, User teacher, DateTime at, bool graded)
    {
        if (at > now) at = now.AddHours(-rnd.Next(2, 20));
        var score = 70 + 5 * rnd.Next(0, 6);
        db.AssignmentSubmissions.Add(new AssignmentSubmission
        {
            EnrollmentId = e.EnrollmentId, ActivityId = task.ActivityId, CourseVersionId = e.CourseVersionId, SubmissionNo = 1, SubmittedAt = at,
            FilePath = PathOf("mau-bien-ban-khao-sat"), FileName = "Biên bản làm việc.pdf", Status = graded ? SubmissionStatus.Graded : SubmissionStatus.Submitted,
            Score = graded ? score : null, Feedback = graded ? (score >= 85 ? "Biên bản rõ việc và thời hạn." : "Đủ ý. Cần ghi rõ người phụ trách từng việc.") : null,
            GradedBy = graded ? teacher.UserId : null, GradedAt = graded ? at.AddDays(1) : null,
        });
        if (graded) Complete(e, task, at.AddDays(1), score);
        else db.ActivityProgress.Add(new ActivityProgress
        {
            EnrollmentId = e.EnrollmentId, ActivityId = task.ActivityId, CourseVersionId = e.CourseVersionId, Status = ProgressStatus.InProgress, LastAccessAt = at,
        });
    }

    private static DateOnly Workday(DateOnly d) => d.DayOfWeek switch
    {
        DayOfWeek.Saturday => d.AddDays(2),
        DayOfWeek.Sunday => d.AddDays(1),
        _ => d,
    };

    // ───────── Diễn đàn, nhật ký ─────────

    private void AddForum(Dictionary<string, Course> courses, List<User> staff, Dictionary<string, User> users)
    {
        void Topic(string code, string title, string content, User author, User replier, string reply)
        {
            var topic = new ForumPost { CourseId = courses[code].CourseId, Title = title, Content = content, CreatedBy = author.UserId };
            db.ForumPosts.Add(topic);
            db.SaveChanges();
            db.ForumPosts.Add(new ForumPost { CourseId = courses[code].CourseId, ParentPostId = topic.PostId, Content = reply, CreatedBy = replier.UserId });
        }
        var an = users.GetValueOrDefault("nv.an") ?? staff[0];
        Topic("GIT-101", "Gộp nhánh bị xung đột ở tệp cấu hình thì chọn bên nào?", "Hai nhánh cùng sửa một dòng trong tệp cấu hình, em nên giữ bên nào ạ?",
            an, users["gv.lan"], "Đừng chọn ngay. Xem hai bên sửa để làm gì, thường phải giữ cả hai ý rồi chạy lại kiểm thử.");
        Topic("ATTT-101", "Khách gửi tệp qua ứng dụng nhắn tin cá nhân thì xử lý sao?", "Khách hay gửi bảng số liệu qua tin nhắn cá nhân cho nhanh. Mình nên làm thế nào?",
            an, users["gv.lan"], "Nhờ khách gửi lại qua hộp thư công ty, rồi xóa tệp trên điện thoại.");
    }

    private void Audit(string action, string entity, long id, string note, User by, DateTime at) =>
        db.AuditLogs.Add(new AuditLog { Action = action, EntityType = entity, EntityId = id, Note = note, UserId = by.UserId, CreatedAt = at });
}
