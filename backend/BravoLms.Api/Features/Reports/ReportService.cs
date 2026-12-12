using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Reports;

/// <summary>
/// Truy vấn báo cáo (S11) đọc từ 4 view (mục 5 đặc tả CSDL): <c>vw_EnrollmentStatus</c>, <c>vw_PathProgress</c>,
/// <c>vw_ClassAttendance</c>, <c>vw_AssessmentResult</c>. Gom nhóm chạy trong SQL Server (không tải toàn bộ ghi danh lên — NFR-P05);
/// mọi định nghĩa đếm/tỷ lệ theo <see cref="ReportRules"/>.
/// </summary>
public class ReportService(AppDbContext db)
{
    private static readonly string W = EnrollmentStatus.Withdrawn, C = EnrollmentStatus.Cancelled;

    // ───────── nguồn dữ liệu ─────────

    public IQueryable<EnrollmentStatusRow> EnrollmentView() =>
        db.Database.SqlQuery<EnrollmentStatusRow>($"SELECT * FROM dbo.vw_EnrollmentStatus");

    public IQueryable<AssessmentResultRow> AssessmentView() =>
        db.Database.SqlQuery<AssessmentResultRow>($"""
            SELECT EnrollmentId, UserId, CourseId, CourseVersionId, ClassId, ActivityId, ActivityTitle, ActivityType, IsRequired, PassScore,
                   AttemptCount, Score, IsPassed, IsLate
            FROM dbo.vw_AssessmentResult
            """);

    public IQueryable<ClassAttendanceRow> AttendanceView() =>
        db.Database.SqlQuery<ClassAttendanceRow>($"""
            SELECT ClassId, EnrollmentId, UserId, SessionId, StartTime, AttendanceStatus, IsAttended FROM dbo.vw_ClassAttendance
            """);

    public IQueryable<PathAssignmentRow> PathView() =>
        db.Database.SqlQuery<PathAssignmentRow>($"""
            SELECT TrainingAssignmentId, UserId, LearningPathId, AssignedAt, PathDueDate, IsRequired, IsPassed FROM dbo.vw_PathProgress
            """);

    /// <summary>Phòng ban được chọn kèm mọi phòng ban con (giống giao học); null = không lọc.</summary>
    public async Task<int[]?> DepartmentScopeAsync(int? departmentId, CancellationToken ct)
    {
        if (departmentId is not { } id) return null;
        var parentOf = await db.Departments.ToDictionaryAsync(d => d.DepartmentId, d => d.ParentId, ct);
        if (!parentOf.ContainsKey(id)) throw new BusinessException("Không tìm thấy phòng ban.", StatusCodes.Status404NotFound);
        return OrgRules.WithDescendants(parentOf, [id]).ToArray();
    }

    internal static (DateTime? From, DateTime? To) Period(DateOnly? from, DateOnly? to)
    {
        try { return ReportRules.Period(from, to); }
        catch (ArgumentException ex) { throw new BusinessException(ex.Message, code: "PERIOD_INVALID"); }
    }

    /// <summary>Danh sách nhân viên (vai trò EMP, kể cả tài khoản đã khóa để giữ lịch sử) kèm số lượt học.</summary>
    public async Task<PagedResult<LearnerRow>> LearnersAsync(LearnerFilter f, CancellationToken ct)
    {
        var valid = (await EnrollmentsAsync(new ReportFilter { From = f.From, To = f.To }, ct))
            .Where(r => r.Status != EnrollmentStatus.Withdrawn && r.Status != EnrollmentStatus.Cancelled);
        var q = db.Users.Where(u => u.Roles.Any(r => r.RoleCode == RoleCodes.Employee));
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var kw = f.Q.Trim();
            q = q.Where(u => u.FullName.Contains(kw) || u.Username.Contains(kw) || u.EmployeeCode.Contains(kw));
        }
        if (await DepartmentScopeAsync(f.DepartmentId, ct) is { } depts) q = q.Where(u => EF.Constant(depts).Contains(u.DepartmentId));
        if (f.PositionId is { } pos) q = q.Where(u => u.PositionId == pos);
        q = f.Has switch
        {
            null or "" => q,
            "ANY" => q.Where(u => valid.Any(r => r.UserId == u.UserId)),
            "NONE" => q.Where(u => !valid.Any(r => r.UserId == u.UserId)),
            "OVERDUE" => q.Where(u => valid.Any(r => r.UserId == u.UserId && r.IsOverdue)),
            EnrollmentStatus.NotStarted => q.Where(u => valid.Any(r => r.UserId == u.UserId && r.Status == EnrollmentStatus.NotStarted)),
            _ => q.Where(u => valid.Any(r => r.UserId == u.UserId && r.Result == f.Has)),
        };
        var sorted = f.Sort switch
        {
            "OVERDUE" => q.OrderByDescending(u => valid.Count(r => r.UserId == u.UserId && r.IsOverdue)).ThenBy(u => u.EmployeeCode),
            "TOTAL" => q.OrderByDescending(u => valid.Count(r => r.UserId == u.UserId)).ThenBy(u => u.EmployeeCode),
            "NAME" => q.OrderBy(u => u.FullName).ThenBy(u => u.EmployeeCode),
            _ => q.OrderBy(u => u.EmployeeCode),
        };
        var page = await sorted
            .Select(u => new { u.UserId, u.EmployeeCode, u.FullName, Dept = u.Department!.Name, Pos = u.Position!.Name })
            .ToPagedAsync(new PageQuery(f.Page, f.PageSize), ct);
        var ids = page.Items.Select(u => u.UserId).ToArray();
        var counts = await valid.Where(r => ids.Contains(r.UserId)).GroupBy(r => r.UserId)
            .Select(g => new
            {
                UserId = g.Key, Total = g.Count(),
                InProgress = g.Count(r => r.Status == EnrollmentStatus.InProgress),
                Completed = g.Count(r => r.Status == EnrollmentStatus.Completed),
                Passed = g.Count(r => r.Result == EnrollmentResults.Passed),
                Failed = g.Count(r => r.Result == EnrollmentResults.Failed),
                Overdue = g.Count(r => r.IsOverdue),
                NotStarted = g.Count(r => r.Status == EnrollmentStatus.NotStarted),
                Closed = g.Count(r => r.Status == EnrollmentStatus.Closed),
            }).ToDictionaryAsync(x => x.UserId, ct);
        return new PagedResult<LearnerRow>(page.Items.Select(u =>
        {
            var c = counts.GetValueOrDefault(u.UserId);
            return new LearnerRow(u.UserId, u.EmployeeCode, u.FullName, u.Dept, u.Pos, c?.Total ?? 0, c?.InProgress ?? 0,
                c?.Completed ?? 0, c?.Passed ?? 0, c?.Failed ?? 0, c?.Overdue ?? 0, c?.NotStarted ?? 0, c?.Closed ?? 0);
        }).ToList(), page.Total, page.Page, page.PageSize);
    }

    /// <summary>Ghi danh theo bộ lọc (kỳ theo ngày ghi danh). Gồm cả ghi danh Rút/Hủy — nơi dùng tự loại khỏi mẫu số.</summary>
    public async Task<IQueryable<EnrollmentStatusRow>> EnrollmentsAsync(ReportFilter f, CancellationToken ct)
    {
        var q = EnrollmentView();
        var (from, to) = Period(f.From, f.To);
        if (from is { } a) q = q.Where(r => r.EnrolledAt >= a);
        if (to is { } b) q = q.Where(r => r.EnrolledAt < b);
        if (await DepartmentScopeAsync(f.DepartmentId, ct) is { } depts) q = q.Where(r => EF.Constant(depts).Contains(r.DepartmentId));
        if (f.CourseId is { } courseId) q = q.Where(r => r.CourseId == courseId);
        if (f.ClassId is { } classId) q = q.Where(r => r.ClassId == classId);
        if (!string.IsNullOrWhiteSpace(f.DeliveryMode)) q = q.Where(r => r.DeliveryMode == f.DeliveryMode);
        if (f.LearningPathId is { } pathId)
        {
            // Khóa thuộc chương trình, của người được giao chương trình (đơn vị đếm vẫn là ghi danh — không đếm lặp)
            var assigned = db.TrainingAssignments.Where(t => t.LearningPathId == pathId && t.Mode == AssignmentModes.Assign
                                                             && t.Status == AssignmentStatus.Active);
            var courses = db.LearningPathCourses.Where(x => x.LearningPathId == pathId).Select(x => x.CourseId);
            q = q.Where(r => courses.Contains(r.CourseId) && assigned.Any(t => t.TargetId == r.UserId));
        }
        return q;
    }

    // ───────── FR06-01 ─────────

    public async Task<DeploymentReport> DeploymentAsync(ReportFilter f, CancellationToken ct)
    {
        var q = await EnrollmentsAsync(f, ct);
        var groups = await q
            .GroupBy(r => new { r.CourseId, r.CourseCode, r.CourseName, r.DeliveryMode, r.ClassId })
            .Select(g => new
            {
                g.Key.CourseId, g.Key.CourseCode, g.Key.CourseName, g.Key.DeliveryMode, g.Key.ClassId,
                Learners = g.Where(r => r.Status != W && r.Status != C).Select(r => r.UserId).Distinct().Count(),
                Total = g.Count(r => r.Status != W && r.Status != C),
                NotStarted = g.Count(r => r.Status == EnrollmentStatus.NotStarted),
                InProgress = g.Count(r => r.Status == EnrollmentStatus.InProgress),
                Completed = g.Count(r => r.Status == EnrollmentStatus.Completed),
                Closed = g.Count(r => r.Status == EnrollmentStatus.Closed),
                Overdue = g.Count(r => r.IsOverdue),
                WithDue = g.Count(r => r.Status != W && r.Status != C && r.DueDate != null),
                Excluded = g.Count(r => r.Status == W || r.Status == C),
            })
            .ToListAsync(ct);
        var classIds = groups.Where(g => g.ClassId != null).Select(g => g.ClassId!.Value).Distinct().ToArray();
        var classCodes = await db.Classes.Where(c => classIds.Contains(c.ClassId)).ToDictionaryAsync(c => c.ClassId, c => c.Code, ct);
        var rows = groups
            .OrderBy(g => g.CourseCode).ThenBy(g => g.ClassId is null ? "" : classCodes[g.ClassId.Value])
            .Select(g => new DeploymentRow(g.CourseId, g.CourseCode, g.CourseName, g.DeliveryMode, g.ClassId,
                g.ClassId is { } cid ? classCodes[cid] : null, g.Learners, g.Total, g.NotStarted, g.InProgress, g.Completed, g.Closed,
                g.Overdue, g.Excluded, ReportRules.Rate(g.Completed, g.Total), ReportRules.Rate(g.Overdue, g.WithDue)))
            .ToArray();
        var learners = await q.Where(r => r.Status != W && r.Status != C).Select(r => r.UserId).Distinct().CountAsync(ct);
        int total = rows.Sum(r => r.Total), completed = rows.Sum(r => r.Completed), overdue = rows.Sum(r => r.Overdue);
        var withDue = groups.Sum(g => g.WithDue);
        var totals = new DeploymentRow(0, "Tổng", "", "", null, null, learners, total, rows.Sum(r => r.NotStarted), rows.Sum(r => r.InProgress),
            completed, rows.Sum(r => r.Closed), overdue, rows.Sum(r => r.Excluded), ReportRules.Rate(completed, total),
            ReportRules.Rate(overdue, withDue));
        return new DeploymentReport(rows, totals);
    }

    /// <summary>
    /// Các đợt giao học và mở đăng ký tạo trong kỳ. Lọc phòng ban: đợt giao chỉ tính người thuộc phòng ban; đợt mở chỉ giữ đợt có đối tượng
    /// là toàn công ty, chức danh hoặc chính phòng ban đó. Lọc khóa/hình thức theo nội dung của đợt; chương trình khớp khi có chứa khóa.
    /// </summary>
    public async Task<BatchReportRow[]> BatchesAsync(ReportFilter f, CancellationToken ct)
    {
        var (from, to) = Period(f.From, f.To);
        var depts = await DepartmentScopeAsync(f.DepartmentId, ct);
        var q = db.TrainingAssignments.AsNoTracking();
        if (from is { } a) q = q.Where(t => t.CreatedAt >= a);
        if (to is { } b) q = q.Where(t => t.CreatedAt < b);
        if (f.ClassId is { } classId) q = q.Where(t => t.ClassId == classId);
        if (f.LearningPathId is { } pathId) q = q.Where(t => t.LearningPathId == pathId);
        if (f.CourseId is { } courseId)
            q = q.Where(t => db.CourseVersions.Any(v => v.CourseVersionId == t.CourseVersionId && v.CourseId == courseId)
                             || db.Classes.Any(c => c.ClassId == t.ClassId && c.CourseId == courseId)
                             || db.LearningPathCourses.Any(x => x.LearningPathId == t.LearningPathId && x.CourseId == courseId));
        if (f.DeliveryMode == DeliveryModes.SelfPaced) q = q.Where(t => t.ClassId == null);
        else if (f.DeliveryMode == DeliveryModes.Blended) q = q.Where(t => t.CourseVersionId == null);
        if (depts is not null)
            q = q.Where(t => t.Mode == AssignmentModes.Assign
                ? db.Users.Any(u => u.UserId == t.TargetId && EF.Constant(depts).Contains(u.DepartmentId))
                : t.TargetType != TargetTypes.Department || (t.TargetId != null && EF.Constant(depts).Contains(t.TargetId.Value)));

        var rows = await q.OrderBy(t => t.TrainingAssignmentId).Select(t => new
        {
            t.TrainingAssignmentId, t.BatchId, t.Mode, t.Status, t.TargetId, t.TargetLabel, t.CreatedAt, t.DueDate, t.OpenFrom, t.OpenUntil,
            Type = t.LearningPathId != null ? "PATH" : t.ClassId != null ? "CLASS" : "COURSE",
            Code = t.LearningPathId != null ? db.LearningPaths.Where(p => p.LearningPathId == t.LearningPathId).Select(p => p.Code).First()
                : t.ClassId != null ? db.Classes.Where(c => c.ClassId == t.ClassId).Select(c => c.Code).First()
                : db.CourseVersions.Where(v => v.CourseVersionId == t.CourseVersionId).Select(v => v.Course!.Code).First(),
            Name = t.LearningPathId != null ? db.LearningPaths.Where(p => p.LearningPathId == t.LearningPathId).Select(p => p.Name).First()
                : t.ClassId != null ? db.Classes.Where(c => c.ClassId == t.ClassId).Select(c => c.Name).First()
                : db.CourseVersions.Where(v => v.CourseVersionId == t.CourseVersionId).Select(v => v.Course!.Name).First(),
        }).ToListAsync(ct);

        var created = await (from t in q
                             join e in db.Enrollments on t.TrainingAssignmentId equals e.TrainingAssignmentId
                             where e.Status != W && e.Status != C
                             group e by t.BatchId into g
                             select new { BatchId = g.Key, Total = g.Count(), Completed = g.Count(e => e.Status == EnrollmentStatus.Completed) })
            .ToDictionaryAsync(x => x.BatchId, ct);
        var self = await RegistrationsAsync(rows.Where(r => r.Mode == AssignmentModes.Open).Select(r => r.BatchId).ToHashSet(), depts, ct);
        var now = DateTime.UtcNow;
        return rows.GroupBy(r => r.BatchId).Select(g =>
        {
            var x = g.First();
            var open = x.Mode == AssignmentModes.Open;
            var active = g.Where(r => r.Status == AssignmentStatus.Active).ToList();
            var (total, completed) = open ? self.GetValueOrDefault(x.BatchId)
                : created.GetValueOrDefault(x.BatchId) is { } c ? (c.Total, c.Completed) : (0, 0);
            var extra = g.Select(r => r.TargetLabel).Distinct().Count() - 1;
            return new BatchReportRow(x.BatchId, x.Mode, x.Type, x.Code, x.Name, extra > 0 ? $"{x.TargetLabel} (+{extra})" : x.TargetLabel,
                EnrollmentRules.BatchState(x.Mode, active.Count, x.OpenFrom, x.OpenUntil, now), Utc(x.CreatedAt), x.DueDate,
                UtcN(x.OpenFrom), UtcN(x.OpenUntil), open ? null : active.Select(r => r.TargetId).Distinct().Count(), total, completed,
                ReportRules.Rate(completed, total));
        }).OrderByDescending(r => r.CreatedAt).ToArray();
    }

    /// <summary>
    /// Lượt tự đăng ký còn hợp lệ theo đợt mở. Ghi danh <c>SELF</c> không gắn <c>TrainingAssignmentId</c>; đợt mở đã dùng được ghi trong
    /// AuditLogs <c>ENROLLMENT_SELF</c> lúc đăng ký nên đọc lại từ đó.
    /// </summary>
    public async Task<Dictionary<Guid, (int Total, int Completed)>> RegistrationsAsync(IReadOnlySet<Guid> batches, int[]? depts, CancellationToken ct)
    {
        if (batches.Count == 0) return [];
        var ids = batches.ToArray();
        var open = db.TrainingAssignments.Where(t => ids.Contains(t.BatchId));
        var logs = await (from e in db.Enrollments
                          where e.Source == EnrollmentSources.Self && e.Status != W && e.Status != C
                                && open.Any(t => e.ClassId != null ? t.ClassId == e.ClassId : t.CourseVersionId == e.CourseVersionId)
                                && (depts == null || db.Users.Any(u => u.UserId == e.UserId && EF.Constant(depts).Contains(u.DepartmentId)))
                          join l in db.AuditLogs on (long?)e.EnrollmentId equals l.EntityId
                          where l.EntityType == "Enrollment" && l.Action == "ENROLLMENT_SELF" && l.DataJson != null
                          select new { l.DataJson, Completed = e.Status == EnrollmentStatus.Completed }).ToListAsync(ct);
        return logs.Select(l => new { Batch = BatchOf(l.DataJson!), l.Completed }).Where(l => l.Batch is { } id && batches.Contains(id))
            .GroupBy(l => l.Batch!.Value).ToDictionary(g => g.Key, g => (g.Count(), g.Count(l => l.Completed)));
    }

    private static Guid? BatchOf(string json)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        foreach (var p in doc.RootElement.EnumerateObject())
            if (p.Name.Equals("batchId", StringComparison.OrdinalIgnoreCase) && p.Value.TryGetGuid(out var id)) return id;
        return null;
    }

    /// <summary>Chi tiết ghi danh theo bộ lọc (để xuất XLSX) — kể cả Rút/Hủy, có cột trạng thái để người dùng tự lọc.</summary>
    public async Task<List<EnrollmentDetailRow>> EnrollmentDetailsAsync(ReportFilter f, CancellationToken ct) =>
        await EnrollmentDetailsAsync(await EnrollmentsAsync(f, ct), ct);

    public async Task<List<EnrollmentDetailRow>> EnrollmentDetailsAsync(IQueryable<EnrollmentStatusRow> q, CancellationToken ct)
    {
        // JOIN thay cho truy vấn con từng dòng: xuất 10.000 dòng trong vài giây (NFR-P02)
        var rows = await (
                from r in q
                join u in db.Users on r.UserId equals u.UserId
                join d in db.Departments on u.DepartmentId equals d.DepartmentId
                join v in db.CourseVersions on r.CourseVersionId equals v.CourseVersionId
                from p in db.Positions.Where(x => x.PositionId == u.PositionId).DefaultIfEmpty()
                from cl in db.Classes.Where(x => x.ClassId == r.ClassId).DefaultIfEmpty()
                from t in db.TrainingAssignments.Where(x => x.TrainingAssignmentId == r.TrainingAssignmentId).DefaultIfEmpty()
                from lp in db.LearningPaths.Where(x => t != null && x.LearningPathId == t.LearningPathId).DefaultIfEmpty()
                orderby r.CourseCode, r.FullName, r.EnrollmentId
                select new
                {
                    r.EnrollmentId, r.FullName, r.CourseCode, r.CourseName, r.DeliveryMode, r.EnrolledAt, r.StartedAt, r.DueDate, r.Status,
                    r.ProgressPercent, r.CompletedAt, r.Result, r.FinalScore, r.IsOverdue,
                    User = new { u.EmployeeCode, Dept = d.Name, Pos = p != null ? p.Name : null },
                    v.VersionNo,
                    ClassCode = cl != null ? cl.Code : null,
                    Ta = t != null ? new { PathCode = lp != null ? lp.Code : null, IsClass = t.ClassId != null } : null,
                })
            .Take(ReportRules.MaxExportRows)
            .ToListAsync(ct);
        return rows.Select(r => new EnrollmentDetailRow(r.EnrollmentId, r.User.EmployeeCode, r.FullName, r.User.Dept, r.User.Pos,
            r.CourseCode, r.CourseName, r.DeliveryMode, r.VersionNo, r.ClassCode,
            ReportRules.SourceLabel(r.Ta is not null, r.Ta?.PathCode, r.Ta?.IsClass ?? false),
            Utc(r.EnrolledAt), UtcN(r.StartedAt), r.DueDate, r.Status, r.ProgressPercent, UtcN(r.CompletedAt), r.Result, r.FinalScore,
            r.IsOverdue)).ToList();
    }

    // ───────── FR06-02 ─────────

    public async Task<ResultReport> ResultsAsync(ReportFilter f, CancellationToken ct)
    {
        var q = await EnrollmentsAsync(f, ct);
        var groups = await q
            .GroupBy(r => new { r.CourseId, r.CourseCode, r.CourseName, r.DeliveryMode })
            .Select(g => new
            {
                g.Key.CourseId, g.Key.CourseCode, g.Key.CourseName, g.Key.DeliveryMode,
                Total = g.Count(r => r.Status != W && r.Status != C),
                Completed = g.Count(r => r.Status == EnrollmentStatus.Completed),
                Passed = g.Count(r => r.Result == EnrollmentResults.Passed),
                Failed = g.Count(r => r.Result == EnrollmentResults.Failed),
                Average = g.Average(r => r.Result != null ? r.FinalScore : null),
            })
            .ToListAsync(ct);
        var rows = groups.OrderBy(g => g.CourseCode)
            .Select(g => ResultOf(g.CourseId, g.CourseCode, g.CourseName, g.DeliveryMode, g.Total, g.Completed, g.Passed, g.Failed, g.Average))
            .ToArray();
        var avg = await q.Where(r => r.Status != W && r.Status != C && r.Result != null).AverageAsync(r => r.FinalScore, ct);
        var totals = ResultOf(0, "Tổng", "", "", rows.Sum(r => r.Total), rows.Sum(r => r.Completed), rows.Sum(r => r.Passed),
            rows.Sum(r => r.Failed), avg);
        return new ResultReport(rows, totals);
    }

    /// <summary>KPI-02 (hoàn thành / hợp lệ) và KPI-03 (đạt / đã có kết quả cuối cùng) cho một nhóm ghi danh.</summary>
    private static ResultRow ResultOf(int courseId, string code, string name, string mode, int total, int completed, int passed, int failed,
        decimal? average) =>
        new(courseId, code, name, mode, total, completed, passed + failed, passed, failed, Round(average),
            ReportRules.Rate(completed, total), ReportRules.Rate(passed, passed + failed));

    /// <summary>Chi tiết kết quả một khóa: thống kê từng quiz/bài tập (<c>vw_AssessmentResult</c>) và từng học viên theo bộ lọc.</summary>
    public async Task<CourseResultDetail> CourseResultAsync(int courseId, ReportFilter f, CancellationToken ct)
    {
        var course = await db.Courses.Where(c => c.CourseId == courseId).Select(c => new { c.Code, c.Name, c.DeliveryMode }).SingleOrDefaultAsync(ct)
                     ?? throw new BusinessException("Không tìm thấy khóa học.", StatusCodes.Status404NotFound);
        f.CourseId = courseId;
        var q = await EnrollmentsAsync(f, ct);
        var report = await ResultsAsync(f, ct);
        var summary = report.Rows.FirstOrDefault() ?? ResultOf(courseId, course.Code, course.Name, course.DeliveryMode, 0, 0, 0, 0, null);

        var validIds = q.Where(r => r.Status != W && r.Status != C).Select(r => r.EnrollmentId);
        var acts = await AssessmentView().Where(a => a.CourseId == courseId && validIds.Contains(a.EnrollmentId))
            .GroupBy(a => new { a.ActivityId, a.CourseVersionId, a.ActivityTitle, a.ActivityType, a.IsRequired, a.PassScore })
            .Select(g => new
            {
                g.Key.ActivityId, g.Key.CourseVersionId, g.Key.ActivityTitle, g.Key.ActivityType, g.Key.IsRequired, g.Key.PassScore,
                Learners = g.Count(),
                Attempted = g.Count(a => a.AttemptCount > 0),
                Scored = g.Count(a => a.Score != null),
                Passed = g.Count(a => a.IsPassed),
                Average = g.Average(a => a.Score),
                Late = g.Count(a => a.IsLate),
            })
            .ToListAsync(ct);
        var versionIds = acts.Select(a => a.CourseVersionId).Distinct().ToArray();
        var versions = await db.CourseVersions.Where(v => versionIds.Contains(v.CourseVersionId)).ToDictionaryAsync(v => v.CourseVersionId, v => v.VersionNo, ct);
        var activities = acts.OrderBy(a => versions[a.CourseVersionId]).ThenBy(a => a.ActivityId)
            .Select(a => new ActivityResultRow(a.ActivityId, versions[a.CourseVersionId], a.ActivityTitle, a.ActivityType, a.IsRequired, a.PassScore,
                a.Learners, a.Attempted, a.Scored, a.Passed, Round(a.Average), ReportRules.Rate(a.Passed, a.Scored), a.Late))
            .ToArray();

        var learners = await q.OrderBy(r => r.Status == W || r.Status == C ? 1 : 0).ThenBy(r => r.FullName).ThenBy(r => r.EnrollmentId)
            .Take(2000)
            .Select(r => new
            {
                r.EnrollmentId, r.FullName, r.Status, r.ProgressPercent, r.Result, r.FinalScore, r.CompletedAt, r.IsOverdue,
                User = db.Users.Where(u => u.UserId == r.UserId).Select(u => new { u.EmployeeCode, Dept = u.Department!.Name }).First(),
                VersionNo = db.CourseVersions.Where(v => v.CourseVersionId == r.CourseVersionId).Select(v => v.VersionNo).First(),
                ClassCode = db.Classes.Where(c => c.ClassId == r.ClassId).Select(c => c.Code).FirstOrDefault(),
            })
            .ToListAsync(ct);
        return new CourseResultDetail(courseId, course.Code, course.Name, summary, activities,
            learners.Select(l => new CourseResultLearner(l.EnrollmentId, l.User.EmployeeCode, l.FullName, l.User.Dept, l.VersionNo, l.ClassCode,
                l.Status, l.ProgressPercent, l.Result, l.FinalScore, UtcN(l.CompletedAt), l.IsOverdue)).ToArray());
    }

    // ───────── FR06-03 ─────────

    /// <summary>
    /// Lượt giao chương trình (KPI-06, FR04-20): mỗi lượt <c>ASSIGN</c> đang hiệu lực, gom các khóa bắt buộc trong <c>vw_PathProgress</c>.
    /// Kỳ lọc theo ngày giao; phòng ban theo người được giao.
    /// </summary>
    public async Task<List<PathAssignmentStat>> PathAssignmentsAsync(DateOnly? from, DateOnly? to, int[]? depts, int? pathId,
        CancellationToken ct)
    {
        var q = PathView();
        var (a, b) = Period(from, to);
        if (a is { } x) q = q.Where(r => r.AssignedAt >= x);
        if (b is { } y) q = q.Where(r => r.AssignedAt < y);
        if (pathId is { } p) q = q.Where(r => r.LearningPathId == p);
        if (depts is not null) q = q.Where(r => db.Users.Any(u => u.UserId == r.UserId && EF.Constant(depts).Contains(u.DepartmentId)));
        var groups = await q.GroupBy(r => new { r.TrainingAssignmentId, r.UserId, r.LearningPathId, r.AssignedAt, r.PathDueDate })
            .Select(g => new
            {
                g.Key.TrainingAssignmentId, g.Key.UserId, g.Key.LearningPathId, g.Key.AssignedAt, g.Key.PathDueDate,
                Required = g.Count(r => r.IsRequired),
                Passed = g.Count(r => r.IsRequired && r.IsPassed),
            })
            .ToListAsync(ct);
        var today = ClassRules.Today(DateTime.UtcNow);
        return groups.Select(g =>
        {
            var done = ReportRules.PathCompleted(g.Required, g.Passed);
            return new PathAssignmentStat(g.TrainingAssignmentId, g.UserId, g.LearningPathId, Utc(g.AssignedAt), g.PathDueDate, g.Required,
                g.Passed, done, ReportRules.PathOverdue(done, g.PathDueDate, today));
        }).ToList();
    }

    public async Task<DepartmentReport> DepartmentsAsync(ReportFilter f, CancellationToken ct)
    {
        var q = await EnrollmentsAsync(f, ct);
        var groups = await q.GroupBy(r => r.DepartmentId)
            .Select(g => new
            {
                DepartmentId = g.Key,
                Learners = g.Where(r => r.Status != W && r.Status != C).Select(r => r.UserId).Distinct().Count(),
                Total = g.Count(r => r.Status != W && r.Status != C),
                Completed = g.Count(r => r.Status == EnrollmentStatus.Completed),
                Overdue = g.Count(r => r.IsOverdue),
                Passed = g.Count(r => r.Status != W && r.Status != C && r.Result == EnrollmentResults.Passed),
                Evaluated = g.Count(r => r.Status != W && r.Status != C && r.Result != null),
            })
            .ToListAsync(ct);
        var depts = await DepartmentScopeAsync(f.DepartmentId, ct);
        var paths = await PathAssignmentsAsync(f.From, f.To, depts, f.LearningPathId, ct);
        var userIds = paths.Select(p => p.UserId).Distinct().ToArray();
        var deptOf = await db.Users.Where(u => userIds.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId, u => u.DepartmentId, ct);
        var pathByDept = paths.GroupBy(p => deptOf[p.UserId]).ToDictionary(g => g.Key, g => g.ToList());
        var ids = groups.Select(g => g.DepartmentId).Union(pathByDept.Keys).ToArray();
        var names = await db.Departments.Where(d => ids.Contains(d.DepartmentId)).ToDictionaryAsync(d => d.DepartmentId, ct);
        var rows = ids.Select(id =>
        {
            var g = groups.FirstOrDefault(x => x.DepartmentId == id);
            var p = pathByDept.GetValueOrDefault(id) ?? [];
            int pc = p.Count(x => x.IsCompleted);
            return new DepartmentRow(id, names[id].Code, names[id].Name, g?.Learners ?? 0, g?.Total ?? 0, g?.Completed ?? 0, g?.Overdue ?? 0,
                ReportRules.Rate(g?.Completed ?? 0, g?.Total ?? 0), p.Count, pc, p.Count(x => x.IsOverdue), ReportRules.Rate(pc, p.Count),
                g?.Evaluated ?? 0, g?.Passed ?? 0);
        }).OrderBy(r => r.DepartmentName).ToArray();
        var learners = await q.Where(r => r.Status != W && r.Status != C).Select(r => r.UserId).Distinct().CountAsync(ct);
        int total = rows.Sum(r => r.Total), completed = rows.Sum(r => r.Completed), pathDone = paths.Count(p => p.IsCompleted);
        var totals = new DepartmentRow(0, "", "Tổng", learners, total, completed, rows.Sum(r => r.Overdue), ReportRules.Rate(completed, total),
            paths.Count, pathDone, paths.Count(p => p.IsOverdue), ReportRules.Rate(pathDone, paths.Count),
            rows.Sum(r => r.Evaluated), rows.Sum(r => r.Passed));
        return new DepartmentReport(rows, totals);
    }

    public async Task<PathReport> PathsAsync(ReportFilter f, CancellationToken ct)
    {
        var depts = await DepartmentScopeAsync(f.DepartmentId, ct);
        var stats = await PathAssignmentsAsync(f.From, f.To, depts, f.LearningPathId, ct);
        var pathIds = stats.Select(s => s.LearningPathId).Distinct().ToArray();
        var paths = await db.LearningPaths.Where(p => pathIds.Contains(p.LearningPathId))
            .Select(p => new
            {
                p.LearningPathId, p.Code, p.Name, p.Status,
                Required = db.LearningPathCourses.Count(x => x.LearningPathId == p.LearningPathId && x.IsRequired),
            })
            .ToDictionaryAsync(p => p.LearningPathId, ct);
        var rows = stats.GroupBy(s => s.LearningPathId).Select(g =>
        {
            var p = paths[g.Key];
            int n = g.Count(), done = g.Count(s => s.IsCompleted), overdue = g.Count(s => s.IsOverdue);
            return new PathRow(p.LearningPathId, p.Code, p.Name, p.Status, p.Required, n, done, n - done - overdue, overdue,
                ReportRules.Rate(done, n));
        }).OrderBy(r => r.Code).ToArray();
        int all = stats.Count, allDone = stats.Count(s => s.IsCompleted), allOver = stats.Count(s => s.IsOverdue);
        return new PathReport(rows, new PathRow(0, "Tổng", "", "", 0, all, allDone, all - allDone - allOver, allOver,
            ReportRules.Rate(allDone, all)));
    }

    /// <summary>Từng lượt giao chương trình (phần chi tiết của BC-DT04), cùng tập với <see cref="PathsAsync"/>.</summary>
    public async Task<PathAssignmentDetailRow[]> PathAssignmentDetailsAsync(ReportFilter f, CancellationToken ct)
    {
        var stats = await PathAssignmentsAsync(f.From, f.To, await DepartmentScopeAsync(f.DepartmentId, ct), f.LearningPathId, ct);
        var userIds = stats.Select(s => s.UserId).Distinct().ToArray();
        var pathIds = stats.Select(s => s.LearningPathId).Distinct().ToArray();
        var users = await db.Users.Where(u => userIds.Contains(u.UserId))
            .Select(u => new { u.UserId, u.EmployeeCode, u.FullName, Dept = u.Department!.Name }).ToDictionaryAsync(u => u.UserId, ct);
        var paths = await db.LearningPaths.Where(p => pathIds.Contains(p.LearningPathId)).Select(p => new { p.LearningPathId, p.Code, p.Name })
            .ToDictionaryAsync(p => p.LearningPathId, ct);
        return stats.Select(s => new PathAssignmentDetailRow(s.TrainingAssignmentId, paths[s.LearningPathId].Code, paths[s.LearningPathId].Name,
                users[s.UserId].EmployeeCode, users[s.UserId].FullName, users[s.UserId].Dept, s.AssignedAt, s.DueDate, s.RequiredCount,
                s.PassedRequired, s.IsCompleted ? "Hoàn thành" : s.IsOverdue ? "Quá hạn" : "Đang thực hiện"))
            .OrderBy(r => r.PathCode).ThenBy(r => r.FullName).ThenBy(r => r.TrainingAssignmentId).ToArray();
    }

    // ───────── FR06-04 ─────────

    /// <summary>Thống kê lớp: ghi danh hợp lệ, hoàn thành, chốt chưa đạt, tham dự (buổi đã bắt đầu — KPI-05), điểm TB, bài chờ chấm.</summary>
    public async Task<List<ClassReportRow>> ClassesAsync(IQueryable<Data.Entities.Class> classes, CancellationToken ct)
    {
        var list = await classes
            .Select(c => new
            {
                c.ClassId, c.Code, c.Name, c.Status, c.StartDate, c.EndDate, c.Capacity,
                Course = db.Courses.Where(x => x.CourseId == c.CourseId).Select(x => new { x.Code, x.Name }).First(),
                VersionNo = db.CourseVersions.Where(v => v.CourseVersionId == c.CourseVersionId).Select(v => v.VersionNo).First(),
                Sessions = db.ClassSessions.Count(s => s.ClassId == c.ClassId && s.Status != SessionStatus.Cancelled),
            })
            .ToListAsync(ct);
        var ids = list.Select(c => c.ClassId).ToArray();
        var teachers = (await db.InstructorAssignments.Where(x => x.ClassId != null && ids.Contains(x.ClassId.Value))
                .OrderByDescending(x => x.IsPrimary)
                .Select(x => new { ClassId = x.ClassId!.Value, Name = db.Users.Where(u => u.UserId == x.UserId).Select(u => u.FullName).First() })
                .ToListAsync(ct))
            .ToLookup(x => x.ClassId, x => x.Name);
        var now = DateTime.UtcNow;
        var enr = await EnrollmentView().Where(r => r.ClassId != null && ids.Contains(r.ClassId.Value) && r.Status != W && r.Status != C)
            .GroupBy(r => r.ClassId!.Value)
            .Select(g => new
            {
                ClassId = g.Key, Learners = g.Count(),
                Completed = g.Count(r => r.Status == EnrollmentStatus.Completed),
                Closed = g.Count(r => r.Status == EnrollmentStatus.Closed),
                Average = g.Average(r => r.Result != null ? r.FinalScore : null),
            })
            .ToDictionaryAsync(x => x.ClassId, ct);
        var att = await AttendanceView().Where(a => ids.Contains(a.ClassId) && a.StartTime <= now)
            .GroupBy(a => a.ClassId)
            .Select(g => new { ClassId = g.Key, Required = g.Count(), Attended = g.Count(a => a.IsAttended) })
            .ToDictionaryAsync(x => x.ClassId, ct);
        var pending = await db.AssignmentSubmissions.Where(s => s.Status == SubmissionStatus.Submitted)
            .Join(db.Enrollments.Where(e => e.ClassId != null && ids.Contains(e.ClassId.Value) && e.Status != W && e.Status != C),
                s => s.EnrollmentId, e => e.EnrollmentId, (s, e) => e.ClassId!.Value)
            .GroupBy(x => x).Select(g => new { ClassId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ClassId, x => x.Count, ct);
        return list.Select(c =>
        {
            var e = enr.GetValueOrDefault(c.ClassId);
            var a = att.GetValueOrDefault(c.ClassId);
            int learners = e?.Learners ?? 0, completed = e?.Completed ?? 0, closed = e?.Closed ?? 0;
            return new ClassReportRow(c.ClassId, c.Code, c.Name, c.Course.Code, c.Course.Name, c.Status, c.StartDate, c.EndDate, c.Capacity,
                learners, completed, closed, learners - completed - closed, a?.Required ?? 0, a?.Attended ?? 0,
                ReportRules.Rate(a?.Attended ?? 0, a?.Required ?? 0), Round(e?.Average), pending.GetValueOrDefault(c.ClassId),
                ReportRules.Rate(completed, learners), c.VersionNo, c.Sessions, string.Join(", ", teachers[c.ClassId]));
        }).OrderByDescending(c => c.StartDate).ThenBy(c => c.ClassCode).ToList();
    }

    /// <summary>Báo cáo khóa Self-paced trong phạm vi <paramref name="courses"/> (GV-08).</summary>
    public async Task<SelfPacedReport> SelfPacedAsync(IQueryable<Data.Entities.Course> courses, SelfPacedFilter f, CancellationToken ct)
    {
        var list = await courses.Where(c => c.DeliveryMode == DeliveryModes.SelfPaced).OrderBy(c => c.Code)
            .Select(c => new { c.CourseId, c.Code, c.Name }).ToListAsync(ct);
        var ids = list.Select(c => c.CourseId).ToArray();
        var valid = (await EnrollmentsAsync(new ReportFilter { From = f.From, To = f.To }, ct))
            .Where(r => EF.Constant(ids).Contains(r.CourseId) && r.Status != W && r.Status != C);
        var groups = await valid.GroupBy(r => r.CourseId)
            .Select(g => new
            {
                CourseId = g.Key, Total = g.Count(),
                NotStarted = g.Count(r => r.Status == EnrollmentStatus.NotStarted),
                InProgress = g.Count(r => r.Status == EnrollmentStatus.InProgress),
                Completed = g.Count(r => r.Status == EnrollmentStatus.Completed),
                Overdue = g.Count(r => r.IsOverdue),
                Passed = g.Count(r => r.Result == EnrollmentResults.Passed),
                Failed = g.Count(r => r.Result == EnrollmentResults.Failed),
                Average = g.Average(r => r.Result != null ? r.FinalScore : null),
            })
            .ToDictionaryAsync(x => x.CourseId, ct);
        var pending = await db.AssignmentSubmissions.Where(s => s.Status == SubmissionStatus.Submitted)
            .Join(valid, s => s.EnrollmentId, r => r.EnrollmentId, (s, r) => r.CourseId)
            .GroupBy(x => x).Select(g => new { CourseId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseId, x => x.Count, ct);
        var rows = list.Select(c =>
        {
            var g = groups.GetValueOrDefault(c.CourseId);
            return new SelfPacedRow(c.CourseId, c.Code, c.Name, g?.Total ?? 0, g?.NotStarted ?? 0, g?.InProgress ?? 0, g?.Completed ?? 0,
                g?.Overdue ?? 0, g?.Passed ?? 0, g?.Failed ?? 0, pending.GetValueOrDefault(c.CourseId), Round(g?.Average),
                ReportRules.Rate(g?.Completed ?? 0, g?.Total ?? 0));
        }).ToArray();
        int total = rows.Sum(r => r.Total), completed = rows.Sum(r => r.Completed);
        var avg = await valid.Where(r => r.Result != null).AverageAsync(r => r.FinalScore, ct);
        return new SelfPacedReport(rows, new SelfPacedRow(0, "Tổng", "", total, rows.Sum(r => r.NotStarted), rows.Sum(r => r.InProgress), completed,
            rows.Sum(r => r.Overdue), rows.Sum(r => r.Passed), rows.Sum(r => r.Failed), rows.Sum(r => r.PendingGrading), Round(avg),
            ReportRules.Rate(completed, total)));
    }

    public async Task<ClassReportDetail> ClassDetailAsync(int classId, CancellationToken ct)
    {
        var summary = (await ClassesAsync(db.Classes.Where(c => c.ClassId == classId), ct)).SingleOrDefault()
                      ?? throw new BusinessException("Không tìm thấy lớp.", StatusCodes.Status404NotFound);
        var now = DateTime.UtcNow;
        var learners = await EnrollmentView().Where(r => r.ClassId == classId && r.Status != W && r.Status != C)
            .OrderBy(r => r.FullName).ThenBy(r => r.EnrollmentId)
            .Select(r => new
            {
                r.EnrollmentId, r.FullName, r.Status, r.Result, r.ProgressPercent, r.FinalScore, r.CompletedAt,
                User = db.Users.Where(u => u.UserId == r.UserId).Select(u => new { u.EmployeeCode, Dept = u.Department!.Name }).First(),
            })
            .ToListAsync(ct);
        var att = await AttendanceView().Where(a => a.ClassId == classId && a.StartTime <= now)
            .GroupBy(a => a.EnrollmentId)
            .Select(g => new
            {
                EnrollmentId = g.Key, Required = g.Count(), Attended = g.Count(a => a.IsAttended),
                Absent = g.Count(a => a.AttendanceStatus == AttendanceStatus.Absent),
            })
            .ToDictionaryAsync(x => x.EnrollmentId, ct);
        var scores = await AssessmentView().Where(a => a.ClassId == classId)
            .GroupBy(a => a.EnrollmentId).Select(g => new { EnrollmentId = g.Key, Average = g.Average(a => a.Score) })
            .ToDictionaryAsync(x => x.EnrollmentId, x => x.Average, ct);
        var ids = learners.Select(l => l.EnrollmentId).ToArray();
        var pending = await db.AssignmentSubmissions.Where(s => ids.Contains(s.EnrollmentId) && s.Status == SubmissionStatus.Submitted)
            .GroupBy(s => s.EnrollmentId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var rows = learners.Select(l =>
        {
            var a = att.GetValueOrDefault(l.EnrollmentId);
            return new ClassLearnerRow(l.EnrollmentId, l.User.EmployeeCode, l.FullName, l.User.Dept, l.Status, l.Result, l.ProgressPercent,
                a?.Required ?? 0, a?.Attended ?? 0, a?.Absent ?? 0, ReportRules.Rate(a?.Attended ?? 0, a?.Required ?? 0),
                Round(scores.GetValueOrDefault(l.EnrollmentId)), pending.GetValueOrDefault(l.EnrollmentId), l.FinalScore, UtcN(l.CompletedAt));
        }).ToArray();
        return new ClassReportDetail(summary, rows);
    }

    // ───────── FR06-05 ─────────

    /// <summary>
    /// Hồ sơ đào tạo: mọi ghi danh (mỗi phiên bản/lần học là một dòng riêng — không ghi đè kết quả cũ), kể cả Rút/Hủy,
    /// và các chương trình được giao kèm tiến độ.
    /// </summary>
    public async Task<TrainingProfile> ProfileAsync(int userId, CancellationToken ct)
    {
        var user = await db.Users.Where(u => u.UserId == userId)
                       .Select(u => new { u.UserId, u.EmployeeCode, u.FullName, Dept = u.Department!.Name, Pos = u.Position!.Name })
                       .SingleOrDefaultAsync(ct)
                   ?? throw new BusinessException("Không tìm thấy nhân viên.", StatusCodes.Status404NotFound);
        var list = await EnrollmentView().Where(r => r.UserId == userId)
            .OrderByDescending(r => r.EnrolledAt).ThenByDescending(r => r.EnrollmentId)
            .Select(r => new
            {
                r.EnrollmentId, r.CourseId, r.CourseCode, r.CourseName, r.DeliveryMode, r.ClassId, r.EnrolledAt, r.DueDate, r.Status,
                r.ProgressPercent, r.Result, r.FinalScore, r.CompletedAt, r.IsOverdue,
                Version = db.CourseVersions.Where(v => v.CourseVersionId == r.CourseVersionId).Select(v => new { v.VersionNo, v.EstimatedHours }).First(),
                ClassCode = db.Classes.Where(c => c.ClassId == r.ClassId).Select(c => c.Code).FirstOrDefault(),
                Ta = db.TrainingAssignments.Where(t => t.TrainingAssignmentId == r.TrainingAssignmentId)
                    .Select(t => new
                    {
                        PathCode = db.LearningPaths.Where(p => p.LearningPathId == t.LearningPathId).Select(p => p.Code).FirstOrDefault(),
                        IsClass = t.ClassId != null,
                    }).FirstOrDefault(),
            })
            .ToListAsync(ct);
        var enrollments = list.Select(r => new ProfileEnrollment(r.EnrollmentId, r.CourseId, r.CourseCode, r.CourseName, r.DeliveryMode,
            r.Version.VersionNo, r.ClassId, r.ClassCode, ReportRules.SourceLabel(r.Ta is not null, r.Ta?.PathCode, r.Ta?.IsClass ?? false),
            Utc(r.EnrolledAt), r.DueDate, r.Status, r.ProgressPercent, r.Result, r.FinalScore, UtcN(r.CompletedAt), r.IsOverdue,
            r.Version.EstimatedHours)).ToArray();

        var stats = await PathAssignmentsForUserAsync(userId, ct);
        var pathIds = stats.Select(s => s.LearningPathId).Distinct().ToArray();
        var paths = await db.LearningPaths.Where(p => pathIds.Contains(p.LearningPathId)).ToDictionaryAsync(p => p.LearningPathId, ct);
        var profilePaths = stats.OrderByDescending(s => s.AssignedAt)
            .Select(s => new ProfilePath(s.TrainingAssignmentId, s.LearningPathId, paths[s.LearningPathId].Code, paths[s.LearningPathId].Name,
                s.AssignedAt, s.DueDate, s.RequiredCount, s.PassedRequired, s.IsCompleted, s.IsOverdue)).ToArray();

        var valid = enrollments.Where(e => ReportRules.IsValid(e.Status)).ToArray();
        var evaluated = valid.Where(e => e.Result != null && e.FinalScore != null).ToArray();
        var summary = new ProfileSummary(valid.Length, valid.Count(e => e.Status == EnrollmentStatus.Completed),
            valid.Count(e => EnrollmentRules.IsActive(e.Status)), valid.Count(e => e.Status == EnrollmentStatus.Closed),
            enrollments.Length - valid.Length, valid.Count(e => e.IsOverdue),
            evaluated.Length == 0 ? null : Round(evaluated.Average(e => e.FinalScore!.Value)),
            valid.Where(e => e.Status == EnrollmentStatus.Completed).Sum(e => e.EstimatedHours ?? 0));
        return new TrainingProfile(user.UserId, user.EmployeeCode, user.FullName, user.Dept, user.Pos, summary, enrollments, profilePaths);
    }

    private async Task<List<PathAssignmentStat>> PathAssignmentsForUserAsync(int userId, CancellationToken ct)
    {
        var groups = await PathView().Where(r => r.UserId == userId)
            .GroupBy(r => new { r.TrainingAssignmentId, r.LearningPathId, r.AssignedAt, r.PathDueDate })
            .Select(g => new
            {
                g.Key.TrainingAssignmentId, g.Key.LearningPathId, g.Key.AssignedAt, g.Key.PathDueDate,
                Required = g.Count(r => r.IsRequired), Passed = g.Count(r => r.IsRequired && r.IsPassed),
            })
            .ToListAsync(ct);
        var today = ClassRules.Today(DateTime.UtcNow);
        return groups.Select(g =>
        {
            var done = ReportRules.PathCompleted(g.Required, g.Passed);
            return new PathAssignmentStat(g.TrainingAssignmentId, userId, g.LearningPathId, Utc(g.AssignedAt), g.PathDueDate, g.Required, g.Passed,
                done, ReportRules.PathOverdue(done, g.PathDueDate, today));
        }).ToList();
    }

    // ───────── Dashboard ─────────

    /// <summary>Dashboard QLĐT (KPI-01 → KPI-06) theo kỳ và phòng ban; biểu đồ theo tháng, trạng thái, khóa nhiều ghi danh, phòng ban.</summary>
    public async Task<DashboardView> DashboardAsync(ReportFilter f, CancellationToken ct)
    {
        var deployment = await DeploymentAsync(f, ct);
        var results = await ResultsAsync(f, ct);
        var t = deployment.Totals;
        var q = await EnrollmentsAsync(f, ct);
        var withDue = await q.CountAsync(r => r.Status != W && r.Status != C && r.DueDate != null, ct);

        // KPI-05: buổi có yêu cầu điểm danh đã bắt đầu, trong kỳ (theo giờ bắt đầu buổi), học viên thuộc phòng ban
        var (from, to) = Period(f.From, f.To);
        var now = DateTime.UtcNow;
        var att = AttendanceView().Where(a => a.StartTime <= now);
        if (from is { } a1) att = att.Where(a => a.StartTime >= a1);
        if (to is { } b1) att = att.Where(a => a.StartTime < b1);
        var depts = await DepartmentScopeAsync(f.DepartmentId, ct);
        if (depts is not null) att = att.Where(a => db.Users.Any(u => u.UserId == a.UserId && EF.Constant(depts).Contains(u.DepartmentId)));
        if (f.ClassId is { } cid) att = att.Where(a => a.ClassId == cid);
        if (f.DeliveryMode == DeliveryModes.SelfPaced) att = att.Where(a => false); // điểm danh chỉ có ở khóa học kết hợp
        if (f.CourseId is { } courseId) att = att.Where(a => db.Classes.Any(c => c.ClassId == a.ClassId && c.CourseId == courseId));
        var attRequired = await att.CountAsync(ct);
        var attended = await att.CountAsync(a => a.IsAttended, ct);

        var paths = await PathAssignmentsAsync(f.From, f.To, depts, f.LearningPathId, ct);
        var pathDone = paths.Count(p => p.IsCompleted);

        var kpis = new[]
        {
            new KpiValue("KPI-01", "Số lượt ghi danh", t.Total, t.Total, null,
                "Lượt ghi danh hợp lệ (không tính Rút học/Hủy) có ngày ghi danh trong kỳ."),
            new KpiValue("KPI-02", "Tỷ lệ hoàn thành", t.Completed, t.Total, ReportRules.Rate(t.Completed, t.Total),
                "Lượt đã hoàn thành / lượt ghi danh hợp lệ."),
            new KpiValue("KPI-03", "Tỷ lệ đạt", results.Totals.Passed, results.Totals.Evaluated, results.Totals.PassRate,
                "Lượt Đạt / lượt đã có kết quả cuối cùng (Đạt hoặc chốt Không đạt)."),
            new KpiValue("KPI-04", "Tỷ lệ quá hạn chưa hoàn thành", t.Overdue, withDue, ReportRules.Rate(t.Overdue, withDue),
                "Lượt đang học/chưa bắt đầu đã quá hạn / lượt hợp lệ có hạn."),
            new KpiValue("KPI-05", "Tỷ lệ tham dự", attended, attRequired, ReportRules.Rate(attended, attRequired),
                "Lượt Có mặt hoặc Đi muộn / lượt học viên × buổi có yêu cầu điểm danh đã diễn ra (theo giờ buổi học)."),
            new KpiValue("KPI-06", "Tỷ lệ hoàn thành chương trình", pathDone, paths.Count, ReportRules.Rate(pathDone, paths.Count),
                "Lượt giao chương trình đã Đạt mọi khóa bắt buộc / lượt giao chương trình (theo ngày giao)."),
        };

        var statuses = new[]
        {
            new StatusSlice(EnrollmentStatus.NotStarted, ReportRules.StatusLabel(EnrollmentStatus.NotStarted), t.NotStarted),
            new StatusSlice(EnrollmentStatus.InProgress, ReportRules.StatusLabel(EnrollmentStatus.InProgress), t.InProgress),
            new StatusSlice(EnrollmentStatus.Completed, ReportRules.StatusLabel(EnrollmentStatus.Completed), t.Completed),
            new StatusSlice(EnrollmentStatus.Closed, ReportRules.StatusLabel(EnrollmentStatus.Closed), t.Closed),
        };

        // Theo tháng (giờ VN): tối đa 12 tháng kết thúc ở cuối kỳ (mặc định 6 tháng gần nhất)
        var end = f.To ?? ClassRules.Today(now);
        var startMonth = new DateOnly(end.Year, end.Month, 1).AddMonths(-5);
        if (f.From is { } fs) startMonth = new DateOnly(fs.Year, fs.Month, 1);
        if (startMonth < new DateOnly(end.Year, end.Month, 1).AddMonths(-11)) startMonth = new DateOnly(end.Year, end.Month, 1).AddMonths(-11);
        var monthFilter = new ReportFilter
        {
            From = startMonth, To = end, DepartmentId = f.DepartmentId, CourseId = f.CourseId, ClassId = f.ClassId,
            DeliveryMode = f.DeliveryMode, LearningPathId = f.LearningPathId,
        };
        var mq = await EnrollmentsAsync(monthFilter, ct);
        var enrolledByMonth = await mq.Where(r => r.Status != W && r.Status != C)
            .Select(r => r.EnrolledAt.AddHours(7)).GroupBy(d => new { d.Year, d.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() }).ToListAsync(ct);
        // Hoàn thành theo tháng hoàn thành (ghi danh trong bộ lọc phòng ban/khóa, không giới hạn ngày ghi danh)
        var cq = await EnrollmentsAsync(new ReportFilter
        {
            DepartmentId = f.DepartmentId, CourseId = f.CourseId, ClassId = f.ClassId, DeliveryMode = f.DeliveryMode, LearningPathId = f.LearningPathId,
        }, ct);
        var (mFrom, mTo) = ReportRules.Period(startMonth, end);
        var completedByMonth = await cq.Where(r => r.Status == EnrollmentStatus.Completed && r.CompletedAt >= mFrom && r.CompletedAt < mTo)
            .Select(r => r.CompletedAt!.Value.AddHours(7)).GroupBy(d => new { d.Year, d.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() }).ToListAsync(ct);
        var months = new List<MonthPoint>();
        for (var m = startMonth; m <= end; m = m.AddMonths(1))
            months.Add(new MonthPoint(m.Year, m.Month,
                enrolledByMonth.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Count ?? 0,
                completedByMonth.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Count ?? 0));

        var top = deployment.Rows.GroupBy(r => new { r.CourseId, r.CourseCode, r.CourseName })
            .Select(g => new TopCourse(g.Key.CourseId, g.Key.CourseCode, g.Key.CourseName, g.Sum(r => r.Total), g.Sum(r => r.Completed),
                ReportRules.Rate(g.Sum(r => r.Completed), g.Sum(r => r.Total))))
            .Where(c => c.Total > 0).OrderByDescending(c => c.Total).ThenBy(c => c.CourseCode).Take(5).ToArray();
        var departments = (await DepartmentsAsync(f, ct)).Rows.Where(d => d.Total > 0).OrderByDescending(d => d.Total).Take(8).ToArray();

        var modeLearners = await q.Where(r => r.Status != W && r.Status != C).GroupBy(r => r.DeliveryMode)
            .Select(g => new { g.Key, Count = g.Select(r => r.UserId).Distinct().Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var modes = DeliveryModes.All.Select(m =>
        {
            var d = deployment.Rows.Where(r => r.DeliveryMode == m).ToArray();
            var s = results.Rows.Where(r => r.DeliveryMode == m).ToArray();
            int total = d.Sum(r => r.Total), completed = d.Sum(r => r.Completed), evaluated = s.Sum(r => r.Evaluated), passed = s.Sum(r => r.Passed);
            return new ModeRow(m, modeLearners.GetValueOrDefault(m), total, completed, d.Sum(r => r.Closed), d.Sum(r => r.Overdue), evaluated,
                passed, ReportRules.Rate(completed, total), ReportRules.Rate(passed, evaluated));
        }).ToArray();

        return new DashboardView(t.Total, t.Learners, kpis, statuses, months.ToArray(), top, departments, modes);
    }

    /// <summary>Việc cần QLĐT xử lý. Mỗi số khớp với danh sách mở ra từ dòng tương ứng ở trang Tổng quan.</summary>
    public async Task<WorkQueue> WorkQueueAsync(CancellationToken ct)
    {
        var today = ClassRules.Today(DateTime.UtcNow);
        return new WorkQueue(
            await db.CourseVersions.CountAsync(v => v.Status == VersionStatus.Pending, ct),
            await db.DocumentVersions.CountAsync(v => v.Status == DocumentVersionStatus.Pending, ct),
            await db.Classes.CountAsync(c => c.Status == ClassStatus.Draft, ct),
            await Training.ClassesController.NeedsFinalize(db, db.Classes).CountAsync(ct),
            await db.Enrollments.CountAsync(e => (e.Status == EnrollmentStatus.NotStarted || e.Status == EnrollmentStatus.InProgress)
                                                 && e.DueDate != null && e.DueDate < today, ct));
    }

    // ───────── tiện ích ─────────

    public static decimal? Round(decimal? v) => v is { } x ? Math.Round(x, 2, MidpointRounding.AwayFromZero) : null;
    private static DateTime Utc(DateTime v) => DateTime.SpecifyKind(v, DateTimeKind.Utc);
    private static DateTime? UtcN(DateTime? v) => v is { } x ? Utc(x) : null;
}
