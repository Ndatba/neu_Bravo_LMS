using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Reports;

/// <summary>
/// Dựng báo cáo theo biểu mẫu nội bộ (FR06-06): BC-DT01 tổng quan (phụ lục 1: triển khai, phụ lục 2: chi tiết ghi danh), BC-DT02 kết quả,
/// BC-DT03 phòng ban, BC-DT04 chương trình, BC-DT05 lớp, HS-DT01 hồ sơ cá nhân. Số liệu lấy từ <see cref="ReportService"/> — cùng nguồn với màn hình.
/// </summary>
public class ReportExports(AppDbContext db, ReportService reports, ScopeService scope)
{
    private const string AllTime = "Kỳ: toàn bộ thời gian";
    private const string ValidNote = "Không tính ghi danh Rút học/Hủy vào mẫu số; tỷ lệ để trống khi mẫu số bằng 0.";
    private const string AttendanceNote = "Tỷ lệ tham dự = lượt Có mặt / lượt học viên × buổi yêu cầu điểm danh đã diễn ra.";

    /// <summary>BC-DT01: chỉ tiêu, tổng hợp theo hình thức, cơ cấu trạng thái; chi tiết = từng ghi danh.</summary>
    public async Task<ReportDocument> DashboardAsync(ReportFilter f, bool detail, CancellationToken ct)
    {
        var d = await reports.DashboardAsync(f, ct);
        var sections = new List<ReportSection>
        {
            new("Tổng hợp", false,
            [
                ReportTable.From<KpiValue>("Chỉ tiêu",
                [
                    new("Mã", k => k.Code, Width: 14), new("Chỉ tiêu", k => k.Name, Width: 32), new("Tử số", k => k.Numerator),
                    new("Mẫu số", k => k.Code == "KPI-01" ? null : k.Denominator), new("Tỷ lệ (%)", k => k.Rate, XlsxExport.PercentFormat),
                ], d.Kpis),
                ReportTable.From<ModeRow>("Theo hình thức học",
                [
                    new("Hình thức", m => ReportRules.ModeLabel(m.DeliveryMode), Width: 20), new("Người học", m => m.Learners),
                    new("Ghi danh hợp lệ", m => m.Total), new("Hoàn thành", m => m.Completed), new("Quá hạn", m => m.Overdue),
                    new("Đạt", m => m.Passed), new("Đã có kết quả", m => m.Evaluated),
                    new("Tỷ lệ hoàn thành (%)", m => m.CompletionRate, XlsxExport.PercentFormat),
                    new("Tỷ lệ đạt (%)", m => m.PassRate, XlsxExport.PercentFormat),
                ], d.Modes),
                ReportTable.From<StatusSlice>("Cơ cấu trạng thái ghi danh",
                [
                    new("Trạng thái", s => s.Label, Width: 20), new("Số lượt", s => s.Count),
                    new("Tỷ lệ (%)", s => ReportRules.Rate(s.Count, d.Enrollments), XlsxExport.PercentFormat),
                ], d.Statuses),
                ReportTable.From<DepartmentRow>("Phòng ban có nhiều ghi danh nhất",
                [
                    new("Mã phòng ban", r => r.DepartmentCode, Width: 14), new("Phòng ban", r => r.DepartmentName, Width: 32), new("Người học", r => r.Learners),
                    new("Ghi danh hợp lệ", r => r.Total), new("Hoàn thành", r => r.Completed), new("Quá hạn", r => r.Overdue),
                    new("Tỷ lệ hoàn thành (%)", r => r.CompletionRate, XlsxExport.PercentFormat),
                ], d.Departments),
            ]),
        };
        if (detail) sections.Add(Enrollments(await reports.EnrollmentDetailsAsync(f, ct)));
        return await DocumentAsync("BC-DT01", null, "Báo cáo tổng quan hoạt động đào tạo", f, sections, ct,
            d.Kpis.Select(k => $"{k.Code}: {k.Definition}"));
    }

    /// <summary>Phụ lục 1 của BC-DT01: theo khóa/lớp và theo đợt triển khai.</summary>
    public async Task<ReportDocument> DeploymentAsync(ReportFilter f, bool detail, CancellationToken ct)
    {
        var r = await reports.DeploymentAsync(f, ct);
        var sections = new List<ReportSection>
        {
            new("Tổng hợp", true,
            [
                ReportTable.From<DeploymentRow>("Theo khóa đào tạo và lớp",
                [
                    new("Mã khóa", x => x.CourseCode, Width: 14), new("Tên khóa", x => x.CourseName, Width: 36),
                    new("Hình thức", x => Mode(x.DeliveryMode), Width: 18), new("Lớp", x => x.ClassCode, Width: 16),
                    new("Số người học", x => x.Learners), new("Lượt ghi danh hợp lệ", x => x.Total), new("Chưa bắt đầu", x => x.NotStarted),
                    new("Đang học", x => x.InProgress), new("Hoàn thành", x => x.Completed), new("Đã chốt, chưa đạt", x => x.Closed),
                    new("Quá hạn", x => x.Overdue), new("Rút/Hủy (không tính)", x => x.Excluded),
                    new("Tỷ lệ hoàn thành (%)", x => x.CompletionRate, XlsxExport.PercentFormat),
                    new("Tỷ lệ quá hạn (%)", x => x.OverdueRate, XlsxExport.PercentFormat),
                ], r.Rows.Append(r.Totals), hasTotal: true),
            ]),
            new("Theo đợt", true,
            [
                ReportTable.From<BatchReportRow>("Theo đợt giao học và mở đăng ký (theo ngày tạo đợt)",
                [
                    new("Loại", b => b.Mode == AssignmentModes.Assign ? "Giao học" : "Mở đăng ký", Width: 14),
                    new("Nội dung", b => b.ContentType == "PATH" ? "Chương trình" : b.ContentType == "CLASS" ? "Lớp" : "Khóa đào tạo", Width: 14),
                    new("Mã", b => b.ContentCode, Width: 18), new("Tên", b => b.ContentName, Width: 34), new("Đối tượng", b => b.TargetLabel, Width: 26),
                    new("Ngày tạo", b => b.CreatedAt, XlsxExport.DateFormat, 12),
                    new("Nhân viên được giao", b => b.People), new("Lượt ghi danh", b => b.Enrollments), new("Hoàn thành", b => b.Completed),
                    new("Hạn hoàn thành", b => b.DueDate, XlsxExport.DateFormat, 12), new("Mở từ", b => b.OpenFrom, XlsxExport.DateFormat, 12),
                    new("Đóng đăng ký", b => b.OpenUntil, XlsxExport.DateFormat, 12), new("Trạng thái", b => BatchStateLabel(b.State), Width: 14),
                ], await reports.BatchesAsync(f, ct)),
            ]),
        };
        if (detail) sections.Add(Enrollments(await reports.EnrollmentDetailsAsync(f, ct)));
        return await DocumentAsync("BC-DT01", "Phụ lục 1", "Báo cáo triển khai đào tạo", f, sections, ct,
            ["Lượt ghi danh của đợt giao chỉ gồm ghi danh do đợt đó tạo mới; ghi danh dùng chung hoặc đã công nhận tính ở đợt ban đầu."]);
    }

    /// <summary>Phụ lục 2 của BC-DT01: chỉ phần chi tiết từng ghi danh.</summary>
    public async Task<ReportDocument> EnrollmentsAsync(ReportFilter f, CancellationToken ct) =>
        await DocumentAsync("BC-DT01", "Phụ lục 2", "Chi tiết ghi danh", f, [Enrollments(await reports.EnrollmentDetailsAsync(f, ct))], ct);

    /// <summary>BC-DT02: kết quả theo khóa; chi tiết = từng ghi danh.</summary>
    public async Task<ReportDocument> ResultsAsync(ReportFilter f, bool detail, CancellationToken ct)
    {
        var r = await reports.ResultsAsync(f, ct);
        var sections = new List<ReportSection>
        {
            new("Tổng hợp", true, [ReportTable.From("Theo khóa đào tạo", ResultColumns, r.Rows.Append(r.Totals), hasTotal: true)]),
        };
        if (detail) sections.Add(Enrollments(await reports.EnrollmentDetailsAsync(f, ct)));
        return await DocumentAsync("BC-DT02", null, "Báo cáo kết quả học tập theo khóa đào tạo", f, sections, ct, [PassNote]);
    }

    private const string PassNote = "Tỷ lệ đạt = lượt Đạt / lượt đã có kết quả cuối cùng (Đạt hoặc Không đạt).";

    private static readonly XlsxColumn<ResultRow>[] ResultColumns =
    [
        new("Mã khóa", x => x.CourseCode, Width: 14), new("Tên khóa", x => x.CourseName, Width: 36), new("Hình thức", x => Mode(x.DeliveryMode), Width: 18),
        new("Lượt ghi danh hợp lệ", x => x.Total), new("Hoàn thành", x => x.Completed), new("Đã có kết quả", x => x.Evaluated),
        new("Đạt", x => x.Passed), new("Không đạt", x => x.Failed), new("Điểm TB", x => x.AverageScore, XlsxExport.ScoreFormat),
        new("Tỷ lệ hoàn thành (%)", x => x.CompletionRate, XlsxExport.PercentFormat),
        new("Tỷ lệ đạt (%)", x => x.PassRate, XlsxExport.PercentFormat),
    ];

    /// <summary>BC-DT02 của một khóa: theo bài kiểm tra/bài tập và từng học viên.</summary>
    public async Task<ReportDocument> CourseResultAsync(int courseId, ReportFilter f, CancellationToken ct)
    {
        var r = await reports.CourseResultAsync(courseId, f, ct);
        ReportSection[] sections =
        [
            new("Tổng hợp", true,
            [
                ReportTable.From("Kết quả khóa đào tạo", ResultColumns, [r.Summary]),
                ReportTable.From<ActivityResultRow>("Theo bài kiểm tra và bài tập",
                [
                    new("Phiên bản", a => a.VersionNo), new("Hoạt động", a => a.Title, Width: 36),
                    new("Loại", a => a.ActivityType == ActivityTypes.Quiz ? "Bài kiểm tra" : "Bài tập"), new("Bắt buộc", a => a.IsRequired),
                    new("Điểm đạt", a => a.PassScore, XlsxExport.ScoreFormat), new("Lượt học", a => a.Learners), new("Đã làm", a => a.Attempted),
                    new("Đã có điểm", a => a.Scored), new("Đạt", a => a.Passed), new("Điểm TB", a => a.AverageScore, XlsxExport.ScoreFormat),
                    new("Tỷ lệ đạt (%)", a => a.PassRate, XlsxExport.PercentFormat),
                ], r.Activities),
            ]),
            new("Chi tiết", true,
            [
                ReportTable.From<CourseResultLearner>("Từng học viên",
                [
                    new("Mã ghi danh", l => l.EnrollmentId), new("Mã NV", l => l.EmployeeCode), new("Họ tên", l => l.FullName, Width: 26),
                    new("Phòng ban", l => l.DepartmentName, Width: 24), new("Phiên bản", l => l.VersionNo), new("Lớp", l => l.ClassCode),
                    new("Trạng thái", l => ReportRules.StatusLabel(l.Status), Width: 20), new("Tiến độ (%)", l => l.ProgressPercent, XlsxExport.PercentFormat),
                    new("Kết quả", l => ReportRules.ResultLabel(l.Result)), new("Điểm", l => l.FinalScore, XlsxExport.ScoreFormat),
                    new("Ngày hoàn thành", l => l.CompletedAt, XlsxExport.DateTimeFormat, 17), new("Quá hạn", l => l.IsOverdue),
                ], r.Learners),
            ]),
        ];
        return await DocumentAsync("BC-DT02", r.CourseCode, $"Kết quả học tập khóa {r.CourseCode} – {r.CourseName}", f, sections, ct, [PassNote]);
    }

    /// <summary>BC-DT03: theo phòng ban; chi tiết = từng ghi danh.</summary>
    public async Task<ReportDocument> DepartmentsAsync(ReportFilter f, bool detail, CancellationToken ct)
    {
        var r = await reports.DepartmentsAsync(f, ct);
        var sections = new List<ReportSection>
        {
            new("Tổng hợp", true,
            [
                ReportTable.From<DepartmentRow>("Theo phòng ban",
                [
                    new("Mã phòng ban", d => d.DepartmentCode, Width: 14), new("Phòng ban", d => d.DepartmentName, Width: 30), new("Số người học", d => d.Learners),
                    new("Lượt ghi danh hợp lệ", d => d.Total), new("Hoàn thành khóa", d => d.Completed), new("Đạt", d => d.Passed),
                    new("Đã có kết quả", d => d.Evaluated), new("Quá hạn", d => d.Overdue),
                    new("Tỷ lệ hoàn thành khóa (%)", d => d.CompletionRate, XlsxExport.PercentFormat),
                    new("Lượt giao chương trình", d => d.PathAssigned), new("Hoàn thành chương trình", d => d.PathCompleted),
                    new("Chương trình quá hạn", d => d.PathOverdue),
                    new("Tỷ lệ hoàn thành chương trình (%)", d => d.PathCompletionRate, XlsxExport.PercentFormat),
                ], r.Rows.Append(r.Totals), hasTotal: true),
            ]),
        };
        if (detail) sections.Add(Enrollments(await reports.EnrollmentDetailsAsync(f, ct)));
        return await DocumentAsync("BC-DT03", null, "Báo cáo đào tạo theo phòng ban", f, sections, ct);
    }

    /// <summary>BC-DT04: theo chương trình; chi tiết = từng lượt giao cho nhân viên.</summary>
    public async Task<ReportDocument> PathsAsync(ReportFilter f, bool detail, CancellationToken ct)
    {
        var r = await reports.PathsAsync(f, ct);
        var sections = new List<ReportSection>
        {
            new("Tổng hợp", false,
            [
                ReportTable.From<PathRow>("Theo chương trình",
                [
                    new("Mã chương trình", p => p.Code, Width: 18), new("Tên chương trình", p => p.Name, Width: 36),
                    new("Số khóa bắt buộc", p => p.LearningPathId == 0 ? null : p.RequiredCourses),
                    new("Lượt giao", p => p.Assigned), new("Hoàn thành", p => p.Completed), new("Đang thực hiện", p => p.InProgress),
                    new("Quá hạn", p => p.Overdue), new("Tỷ lệ hoàn thành (%)", p => p.CompletionRate, XlsxExport.PercentFormat),
                ], r.Rows.Append(r.Totals), hasTotal: true),
            ]),
        };
        if (detail)
            sections.Add(new("Chi tiết", true,
            [
                ReportTable.From<PathAssignmentDetailRow>("Từng lượt giao chương trình",
                [
                    new("Mã lượt giao", p => p.TrainingAssignmentId), new("Mã chương trình", p => p.PathCode, Width: 18),
                    new("Tên chương trình", p => p.PathName, Width: 32), new("Mã NV", p => p.EmployeeCode), new("Họ tên", p => p.FullName, Width: 26),
                    new("Phòng ban", p => p.DepartmentName, Width: 24), new("Ngày giao", p => p.AssignedAt, XlsxExport.DateFormat, 12),
                    new("Hạn", p => p.DueDate, XlsxExport.DateFormat, 12), new("Khóa bắt buộc", p => p.RequiredCount),
                    new("Khóa đã đạt", p => p.PassedRequired), new("Tình trạng", p => p.State, Width: 16),
                ], await reports.PathAssignmentDetailsAsync(f, ct)),
            ]));
        return await DocumentAsync("BC-DT04", null, "Báo cáo tiến độ chương trình đào tạo", f, sections, ct,
            ["Hoàn thành = đã đạt mọi khóa bắt buộc, kể cả khóa được công nhận từ ghi danh khác. Bộ lọc khóa và hình thức không áp dụng cho báo cáo này."]);
    }

    /// <summary>BC-DT05: theo lớp trong phạm vi <paramref name="classes"/>; chi tiết = từng ghi danh của các lớp.</summary>
    public async Task<ReportDocument> ClassesAsync(IQueryable<Class> classes, ClassReportFilter f, bool detail, CancellationToken ct)
    {
        var rows = await reports.ClassesAsync(classes, ct);
        var sections = new List<ReportSection>
        {
            new("Tổng hợp", true,
            [
                ReportTable.From<ClassReportRow>("Theo lớp",
                [
                    new("Mã lớp", c => c.ClassCode, Width: 20), new("Tên lớp", c => c.ClassName, Width: 30), new("Mã khóa", c => c.CourseCode),
                    new("Phiên bản", c => c.VersionNo), new("Giảng viên", c => c.Instructors, Width: 24),
                    new("Trạng thái", c => ReportRules.ClassStatusLabel(c.Status), Width: 18), new("Bắt đầu", c => c.StartDate, XlsxExport.DateFormat, 12),
                    new("Kết thúc", c => c.EndDate, XlsxExport.DateFormat, 12), new("Số buổi", c => c.SessionCount),
                    new("Sức chứa", c => c.Capacity), new("Học viên", c => c.Learners), new("Hoàn thành", c => c.Completed),
                    new("Đã chốt, chưa đạt", c => c.Closed), new("Đang học", c => c.Active),
                    new("Lượt yêu cầu tham dự", c => c.AttendanceRequired), new("Lượt tham dự", c => c.AttendanceAttended),
                    new("Tỷ lệ tham dự (%)", c => c.AttendanceRate, XlsxExport.PercentFormat), new("Điểm TB", c => c.AverageScore, XlsxExport.ScoreFormat),
                    new("Bài chờ chấm", c => c.PendingGrading), new("Tỷ lệ hoàn thành (%)", c => c.CompletionRate, XlsxExport.PercentFormat),
                ], rows),
            ]),
        };
        if (detail)
        {
            var ids = rows.Select(r => r.ClassId).ToArray();
            sections.Add(Enrollments(await reports.EnrollmentDetailsAsync(
                reports.EnrollmentView().Where(r => r.ClassId != null && EF.Constant(ids).Contains(r.ClassId.Value)), ct)));
        }
        var lines = new List<string> { scope.IsTrainingManager ? "Phạm vi: toàn công ty" : "Phạm vi: lớp được phân công" };
        if (f.CourseId is { } course) lines.Add($"Khóa đào tạo: {await CourseNameAsync(course, ct)}");
        if (!string.IsNullOrWhiteSpace(f.Status)) lines.Add($"Trạng thái lớp: {ReportRules.ClassStatusLabel(f.Status)}");
        if (f.InstructorId is { } ins)
            lines.Add($"Giảng viên: {await db.Users.Where(u => u.UserId == ins).Select(u => u.FullName).FirstOrDefaultAsync(ct)}");
        return new ReportDocument("BC-DT05", null, "Báo cáo tình hình lớp đào tạo", FileNameOf("BC-DT05", f.From, f.To),
            f.From is null && f.To is null ? AllTime : $"Kỳ (lớp có thời gian học trong kỳ): {Fmt(f.From)} – {Fmt(f.To)}",
            lines.ToArray(), ["Sức chứa để trống nghĩa là không giới hạn.", AttendanceNote, ValidNote], await PreparerAsync(ct), DateTime.UtcNow,
            sections.ToArray());
    }

    /// <summary>BC-DT05 của một lớp: từng học viên.</summary>
    public async Task<ReportDocument> ClassDetailAsync(int classId, CancellationToken ct)
    {
        var r = await reports.ClassDetailAsync(classId, ct);
        var s = r.Summary;
        ReportSection[] sections =
        [
            new("Chi tiết", true,
            [
                ReportTable.From<ClassLearnerRow>("Từng học viên",
                [
                    new("Mã NV", l => l.EmployeeCode), new("Họ tên", l => l.FullName, Width: 26), new("Phòng ban", l => l.DepartmentName, Width: 24),
                    new("Trạng thái", l => ReportRules.StatusLabel(l.Status), Width: 20), new("Kết quả", l => ReportRules.ResultLabel(l.Result)),
                    new("Tiến độ (%)", l => l.ProgressPercent, XlsxExport.PercentFormat), new("Buổi yêu cầu (đã diễn ra)", l => l.SessionsRequired),
                    new("Buổi tham dự", l => l.SessionsAttended), new("Buổi vắng", l => l.SessionsAbsent),
                    new("Tỷ lệ tham dự (%)", l => l.AttendanceRate, XlsxExport.PercentFormat),
                    new("Điểm TB bài kiểm tra, bài tập", l => l.AssessmentAverage, XlsxExport.ScoreFormat), new("Bài chờ chấm", l => l.PendingGrading),
                    new("Điểm tổng kết", l => l.FinalScore, XlsxExport.ScoreFormat), new("Ngày hoàn thành", l => l.CompletedAt, XlsxExport.DateTimeFormat, 17),
                ], r.Learners),
            ]),
        ];
        return new ReportDocument("BC-DT05", s.ClassCode, $"Báo cáo lớp {s.ClassCode} – {s.ClassName}", $"BRAVO_BC-DT05_{s.ClassCode}_{Today()}",
            $"Thời gian lớp: {Fmt(s.StartDate)} – {Fmt(s.EndDate)}",
            [
                $"Khóa đào tạo: {s.CourseCode} – {s.CourseName} (bản {s.VersionNo})", $"Giảng viên: {(s.Instructors == "" ? "chưa phân công" : s.Instructors)}",
                $"Trạng thái lớp: {ReportRules.ClassStatusLabel(s.Status)}; {s.Learners} học viên; {s.SessionCount} buổi",
            ], [AttendanceNote, ValidNote], await PreparerAsync(ct), DateTime.UtcNow, sections);
    }

    /// <summary>HS-DT01: lịch sử ghi danh và các chương trình được giao.</summary>
    public async Task<ReportDocument> ProfileAsync(int userId, CancellationToken ct)
    {
        var p = await reports.ProfileAsync(userId, ct);
        var s = p.Summary;
        ReportSection[] sections =
        [
            new("Lịch sử học tập", true,
            [
                ReportTable.From<ProfileEnrollment>("Lịch sử học tập",
                [
                    new("Mã khóa", e => e.CourseCode), new("Tên khóa", e => e.CourseName, Width: 34), new("Hình thức", e => Mode(e.DeliveryMode), Width: 18),
                    new("Phiên bản", e => e.VersionNo), new("Lớp", e => e.ClassCode), new("Nguồn", e => e.SourceLabel, Width: 22),
                    new("Ngày ghi danh", e => e.EnrolledAt, XlsxExport.DateTimeFormat, 17), new("Hạn", e => e.DueDate, XlsxExport.DateFormat, 12),
                    new("Trạng thái", e => ReportRules.StatusLabel(e.Status), Width: 20), new("Tiến độ (%)", e => e.ProgressPercent, XlsxExport.PercentFormat),
                    new("Kết quả", e => ReportRules.ResultLabel(e.Result)), new("Điểm", e => e.FinalScore, XlsxExport.ScoreFormat),
                    new("Ngày hoàn thành", e => e.CompletedAt, XlsxExport.DateTimeFormat, 17), new("Số giờ", e => e.EstimatedHours, "0.#"),
                ], p.Enrollments),
            ]),
            new("Chương trình", true,
            [
                ReportTable.From<ProfilePath>("Chương trình được giao",
                [
                    new("Mã chương trình", e => e.Code, Width: 18), new("Tên chương trình", e => e.Name, Width: 36),
                    new("Ngày giao", e => e.AssignedAt, XlsxExport.DateFormat, 12), new("Hạn", e => e.DueDate, XlsxExport.DateFormat, 12),
                    new("Khóa bắt buộc", e => e.RequiredCount), new("Khóa đã đạt", e => e.PassedRequired),
                    new("Tình trạng", e => e.IsCompleted ? "Hoàn thành" : e.IsOverdue ? "Quá hạn" : "Đang thực hiện", Width: 16),
                ], p.Paths),
            ]),
        ];
        return new ReportDocument("HS-DT01", null, $"Hồ sơ đào tạo cá nhân – {p.FullName}", $"BRAVO_HS-DT01_{p.EmployeeCode}_{Today()}", AllTime,
            [
                $"Nhân viên: {p.FullName} ({p.EmployeeCode})", $"Phòng ban: {p.DepartmentName}; chức danh: {p.PositionName ?? "chưa có"}",
                $"{s.Total} lượt hợp lệ: {s.Completed} hoàn thành, {s.Active} đang hiệu lực, {s.Closed} đã chốt chưa đạt; "
                + $"{XlsxExport.Text(s.CompletedHours, "0.#")} giờ đã hoàn thành",
            ], ["Mỗi lần học là một dòng riêng. Lượt Rút học/Hủy vẫn liệt kê nhưng không tính vào số lượt hợp lệ."],
            await PreparerAsync(ct), DateTime.UtcNow, sections);
    }

    // ───────── hỗ trợ ─────────

    private static ReportSection Enrollments(IEnumerable<EnrollmentDetailRow> rows) => new("Chi tiết", true,
    [
        ReportTable.From<EnrollmentDetailRow>("Chi tiết ghi danh",
        [
            new("Mã ghi danh", x => x.EnrollmentId), new("Mã NV", x => x.EmployeeCode), new("Họ tên", x => x.FullName, Width: 26),
            new("Phòng ban", x => x.DepartmentName, Width: 24), new("Chức danh", x => x.PositionName, Width: 20),
            new("Mã khóa", x => x.CourseCode), new("Tên khóa", x => x.CourseName, Width: 32), new("Hình thức", x => Mode(x.DeliveryMode), Width: 18),
            new("Phiên bản", x => x.VersionNo), new("Lớp", x => x.ClassCode), new("Nguồn", x => x.SourceLabel, Width: 22),
            new("Ngày ghi danh", x => x.EnrolledAt, XlsxExport.DateTimeFormat, 17), new("Bắt đầu học", x => x.StartedAt, XlsxExport.DateTimeFormat, 17),
            new("Hạn hoàn thành", x => x.DueDate, XlsxExport.DateFormat), new("Trạng thái", x => ReportRules.StatusLabel(x.Status), Width: 20),
            new("Tiến độ (%)", x => x.ProgressPercent, XlsxExport.PercentFormat), new("Ngày hoàn thành", x => x.CompletedAt, XlsxExport.DateTimeFormat, 17),
            new("Kết quả", x => ReportRules.ResultLabel(x.Result)), new("Điểm", x => x.FinalScore, XlsxExport.ScoreFormat), new("Quá hạn", x => x.IsOverdue),
        ], rows),
    ]);

    /// <summary>Báo cáo theo <see cref="ReportFilter"/>: kỳ và phạm vi lấy từ bộ lọc — để đối chiếu được với màn hình.</summary>
    private async Task<ReportDocument> DocumentAsync(string code, string? appendix, string title, ReportFilter f, IReadOnlyList<ReportSection> sections,
        CancellationToken ct, IEnumerable<string>? notes = null)
    {
        var lines = new List<string>
        {
            f.DepartmentId is { } d
                ? $"Phòng ban: {await db.Departments.Where(x => x.DepartmentId == d).Select(x => x.Name).FirstOrDefaultAsync(ct)} (gồm phòng ban con)"
                : "Phạm vi: toàn công ty",
        };
        if (f.CourseId is { } c) lines.Add($"Khóa đào tạo: {await CourseNameAsync(c, ct)}");
        if (f.ClassId is { } cl) lines.Add($"Lớp: {await db.Classes.Where(x => x.ClassId == cl).Select(x => x.Code).FirstOrDefaultAsync(ct)}");
        if (!string.IsNullOrWhiteSpace(f.DeliveryMode)) lines.Add($"Hình thức: {Mode(f.DeliveryMode)}");
        if (f.LearningPathId is { } p)
            lines.Add($"Chương trình: {await db.LearningPaths.Where(x => x.LearningPathId == p).Select(x => x.Code + " – " + x.Name).FirstOrDefaultAsync(ct)}");
        var suffix = appendix switch { null => "", "Phụ lục 1" => "-PL1", "Phụ lục 2" => "-PL2", _ => "_" + appendix };
        return new ReportDocument(code, appendix, title, FileNameOf(code + suffix, f.From, f.To),
            f.From is null && f.To is null ? AllTime : $"Kỳ (theo ngày ghi danh, ngày giao): {Fmt(f.From)} – {Fmt(f.To)}", lines.ToArray(),
            [
                .. notes ?? [], ValidNote, "Trạng thái, quá hạn và phòng ban lấy theo dữ liệu hiện tại lúc trích xuất.",
                "Một ghi danh dùng chung cho nhiều chương trình chỉ đếm một lần.",
            ], await PreparerAsync(ct), DateTime.UtcNow, sections.ToArray());
    }

    private static string? Mode(string mode) => mode == "" ? null : ReportRules.ModeLabel(mode);

    private static string BatchStateLabel(string state) => state switch
    {
        "ACTIVE" => "Đang áp dụng", "UPCOMING" => "Sắp mở", "OPEN" => "Đang mở", "CLOSED" => "Đã đóng", "CANCELLED" => "Đã hủy", _ => state,
    };

    private async Task<string> PreparerAsync(CancellationToken ct)
    {
        var uid = scope.UserId;
        return await db.Users.Where(u => u.UserId == uid).Select(u => u.FullName).SingleAsync(ct);
    }

    private async Task<string?> CourseNameAsync(int id, CancellationToken ct) =>
        await db.Courses.Where(x => x.CourseId == id).Select(x => x.Code + " – " + x.Name).FirstOrDefaultAsync(ct);

    private static string FileNameOf(string code, DateOnly? from, DateOnly? to) =>
        $"BRAVO_{code}_" + (from is null && to is null ? $"toan-bo-den-{Today()}" : $"{from?.ToString("yyyyMMdd") ?? "dau"}-{to?.ToString("yyyyMMdd") ?? Today()}");

    private static string Today() => ClassRules.Today(DateTime.UtcNow).ToString("yyyyMMdd");

    private static string Fmt(DateOnly? d) => d?.ToString("dd/MM/yyyy") ?? "…";
}
