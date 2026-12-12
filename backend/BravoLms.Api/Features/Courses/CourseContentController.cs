using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using BravoLms.Api.Features.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Courses;

public record ActivityDto(int ActivityId, int ModuleId, string Title, string? Description, string ActivityType,
    bool IsRequired, int SortOrder, int? EstimatedMinutes, int? PrerequisiteActivityId,
    string? ContentPath, int? DocumentVersionId, string? DocumentTitle, int? VideoDurationSec, byte? MinWatchPercent,
    bool RequireReadConfirm, int? TimeLimitMinutes, int? MaxAttempts, string? Instructions, int? DueOffsetDays,
    bool AllowResubmit, decimal? PassScore, bool RequireAttendance, int QuestionCount);

public record ModuleDto(int ModuleId, string Title, int SortOrder, List<ActivityDto> Activities);

public record VersionOutline(int CourseVersionId, int CourseId, string CourseCode, string CourseName, string DeliveryMode,
    int VersionNo, string Status, decimal? EstimatedHours, int? DefaultCompletionDays, string? ChangeNote, string? ReviewNote,
    bool CanEdit, List<ModuleDto> Modules);

public record UpdateVersionRequest([Range(0.1, 9999)] decimal? EstimatedHours, [Range(1, 3650)] int? DefaultCompletionDays,
    [MaxLength(1000)] string? ChangeNote);

public record SaveModuleRequest([Required, MaxLength(250)] string Title);

public record SaveActivityRequest(
    [Required, MaxLength(250)] string Title,
    string? Description,
    [Required] string ActivityType,
    bool IsRequired = true,
    [Range(1, 10000)] int? EstimatedMinutes = null,
    int? PrerequisiteActivityId = null,
    // VIDEO, DOCUMENT
    [MaxLength(500)] string? ContentPath = null,
    int? DocumentVersionId = null,
    [Range(1, 86400)] int? VideoDurationSec = null,
    [Range(1, 100)] byte? MinWatchPercent = null,
    bool RequireReadConfirm = false,
    // QUIZ
    [Range(1, 600)] int? TimeLimitMinutes = null,
    [Range(1, 100)] int? MaxAttempts = null,
    // ASSIGNMENT
    string? Instructions = null,
    [Range(1, 365)] int? DueOffsetDays = null,
    bool AllowResubmit = false,
    // QUIZ, ASSIGNMENT (thang 0–100, PL-04)
    [Range(0, 100)] decimal? PassScore = null,
    // SESSION
    bool RequireAttendance = true);

public record LibraryDocumentOption(int DocumentVersionId, string Title, int VersionNo, string FileName);

/// <summary>
/// FR02-04 Cấu trúc khóa đào tạo, FR02-05 Học liệu, FR02-06 Hình thức và hoàn thành.
/// Chỉ phiên bản Nháp được sửa (phiên bản đã gửi duyệt/xuất bản là bất biến). QLĐT hoặc GV phụ trách khóa.
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class CourseContentController(AppDbContext db, ScopeService scope, FileStorage storage, VersionAccess access,
    DocumentPolicy documents, BravoLms.Api.Features.Learning.LearningService learning) : ControllerBase
{
    private static readonly string[] VideoExtensions = [".mp4"];
    private static readonly string[] DocumentExtensions = [".pdf", ".docx", ".xlsx", ".pptx"];

    // ───────── Phiên bản ─────────

    [HttpGet("course-versions/{vid:int}/outline")]
    public async Task<VersionOutline> Outline(int vid, CancellationToken ct)
    {
        var v = await LoadVersionAsync(vid, forEdit: false, ct);
        var course = await db.Courses.AsNoTracking().SingleAsync(c => c.CourseId == v.CourseId, ct);
        var modules = await db.Modules.AsNoTracking().Where(m => m.CourseVersionId == vid).OrderBy(m => m.SortOrder).ToListAsync(ct);
        var activities = await db.LearningActivities.AsNoTracking().Where(a => a.CourseVersionId == vid)
            .OrderBy(a => a.SortOrder)
            .Select(a => new
            {
                a,
                Questions = db.Questions.Count(q => q.ActivityId == a.ActivityId),
                DocTitle = a.DocumentVersionId == null ? null
                    : db.DocumentVersions.Where(d => d.DocumentVersionId == a.DocumentVersionId)
                        .Join(db.Documents, d => d.DocumentId, d => d.DocumentId, (dv, d) => d.Title + " (bản " + dv.VersionNo + ")")
                        .FirstOrDefault(),
            }).ToListAsync(ct);

        return new VersionOutline(v.CourseVersionId, course.CourseId, course.Code, course.Name, course.DeliveryMode, v.VersionNo,
            v.Status, v.EstimatedHours, v.DefaultCompletionDays, v.ChangeNote, v.ReviewNote, v.Status == VersionStatus.Draft,
            modules.Select(m => new ModuleDto(m.ModuleId, m.Title, m.SortOrder,
                activities.Where(x => x.a.ModuleId == m.ModuleId).Select(x => ToDto(x.a, x.Questions, x.DocTitle)).ToList())).ToList());
    }

    [HttpPut("course-versions/{vid:int}")]
    public async Task<IActionResult> UpdateVersion(int vid, UpdateVersionRequest req, CancellationToken ct)
    {
        var v = await LoadVersionAsync(vid, forEdit: true, ct);
        v.EstimatedHours = req.EstimatedHours;
        v.DefaultCompletionDays = req.DefaultCompletionDays;
        v.ChangeNote = string.IsNullOrWhiteSpace(req.ChangeNote) ? null : req.ChangeNote.Trim();
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ───────── Chương ─────────

    [HttpPost("course-versions/{vid:int}/modules")]
    public async Task<ModuleDto> CreateModule(int vid, SaveModuleRequest req, CancellationToken ct)
    {
        await LoadVersionAsync(vid, forEdit: true, ct);
        var max = await db.Modules.Where(m => m.CourseVersionId == vid).MaxAsync(m => (int?)m.SortOrder, ct) ?? 0;
        var m = new Module { CourseVersionId = vid, Title = req.Title.Trim(), SortOrder = max + 1 };
        db.Modules.Add(m);
        await db.SaveChangesAsync(ct);
        return new ModuleDto(m.ModuleId, m.Title, m.SortOrder, []);
    }

    [HttpPut("modules/{id:int}")]
    public async Task<IActionResult> UpdateModule(int id, SaveModuleRequest req, CancellationToken ct)
    {
        var m = await LoadModuleAsync(id, ct);
        m.Title = req.Title.Trim();
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Xóa chương cùng các hoạt động bên trong (chỉ ở bản Nháp — chưa có ai học).</summary>
    [HttpDelete("modules/{id:int}")]
    public async Task<IActionResult> DeleteModule(int id, CancellationToken ct)
    {
        var m = await LoadModuleAsync(id, ct);
        var ids = await db.LearningActivities.Where(a => a.ModuleId == id).Select(a => a.ActivityId).ToListAsync(ct);
        await RemoveActivitiesAsync(m.CourseVersionId, ids, ct);
        db.Modules.Remove(m);
        await db.SaveChangesAsync(ct);
        await RenumberModulesAsync(m.CourseVersionId, ct);
        return NoContent();
    }

    [HttpPost("modules/{id:int}/move")]
    public async Task<IActionResult> MoveModule(int id, [FromQuery] string direction, CancellationToken ct)
    {
        var m = await LoadModuleAsync(id, ct);
        var list = await db.Modules.Where(x => x.CourseVersionId == m.CourseVersionId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        Swap(list, list.FindIndex(x => x.ModuleId == id), direction, (x, o) => x.SortOrder = o);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ───────── Hoạt động ─────────

    [HttpPost("modules/{moduleId:int}/activities")]
    public async Task<ActivityDto> CreateActivity(int moduleId, SaveActivityRequest req, CancellationToken ct)
    {
        var m = await LoadModuleAsync(moduleId, ct);
        var a = new LearningActivity { ModuleId = moduleId, CourseVersionId = m.CourseVersionId, ActivityType = req.ActivityType };
        await ApplyAsync(a, req, ct);
        a.SortOrder = (await db.LearningActivities.Where(x => x.ModuleId == moduleId).MaxAsync(x => (int?)x.SortOrder, ct) ?? 0) + 1;
        db.LearningActivities.Add(a);
        await db.SaveChangesAsync(ct);
        return ToDto(a, 0, null);
    }

    /// <summary>Sửa hoạt động; không đổi được loại (xóa và tạo lại nếu cần).</summary>
    [HttpPut("activities/{id:int}")]
    public async Task<ActivityDto> UpdateActivity(int id, SaveActivityRequest req, CancellationToken ct)
    {
        var a = await LoadActivityAsync(id, ct);
        if (req.ActivityType != a.ActivityType) throw new BusinessException("Không đổi được loại hoạt động.");
        await ApplyAsync(a, req, ct);
        await db.SaveChangesAsync(ct);
        return ToDto(a, await db.Questions.CountAsync(q => q.ActivityId == id, ct), null);
    }

    [HttpDelete("activities/{id:int}")]
    public async Task<IActionResult> DeleteActivity(int id, CancellationToken ct)
    {
        var a = await LoadActivityAsync(id, ct);
        await RemoveActivitiesAsync(a.CourseVersionId, [id], ct);
        await db.SaveChangesAsync(ct);
        var rest = await db.LearningActivities.Where(x => x.ModuleId == a.ModuleId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        for (var i = 0; i < rest.Count; i++) rest[i].SortOrder = i + 1;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("activities/{id:int}/move")]
    public async Task<IActionResult> MoveActivity(int id, [FromQuery] string direction, CancellationToken ct)
    {
        var a = await LoadActivityAsync(id, ct);
        var list = await db.LearningActivities.Where(x => x.ModuleId == a.ModuleId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        Swap(list, list.FindIndex(x => x.ActivityId == id), direction, (x, o) => x.SortOrder = o);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ───────── Học liệu ─────────

    /// <summary>Tải học liệu cho phiên bản đang soạn; trả đường dẫn để gắn vào hoạt động VIDEO/DOCUMENT.</summary>
    [HttpPost("course-versions/{vid:int}/files")]
    [DisableRequestSizeLimit]
    [RequestFormLimits(MultipartBodyLengthLimit = long.MaxValue)]
    public async Task<StoredFile> Upload(int vid, [FromQuery] string kind, IFormFile file, CancellationToken ct)
    {
        var v = await LoadVersionAsync(vid, forEdit: true, ct);
        var exts = kind switch
        {
            "video" => VideoExtensions,
            "document" => DocumentExtensions,
            _ => throw new BusinessException("Loại học liệu phải là video hoặc document."),
        };
        return await storage.SaveAsync(file, $"courses/{v.CourseId}/v{vid}", exts, ct);
    }

    /// <summary>
    /// Tài liệu kho để gắn vào hoạt động DOCUMENT (FR02-16): đã công bố, người soạn được xem (FR02-13),
    /// lấy phiên bản hiện hành (đã duyệt). Nhiều hoạt động dùng chung một phiên bản, không sao chép tệp.
    /// </summary>
    [HttpGet("course-versions/library-documents")]
    [Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
    public async Task<List<LibraryDocumentOption>> LibraryDocuments([FromQuery] string? search, CancellationToken ct)
    {
        var viewer = await documents.ViewerAsync(ct);
        var visible = documents.Visible(db.Documents.AsNoTracking(), viewer);
        if (!string.IsNullOrWhiteSpace(search)) visible = visible.Where(d => d.Title.Contains(search));
        return await (from d in visible
                      join dv in db.DocumentVersions on d.CurrentVersionId equals dv.DocumentVersionId
                      where dv.Status == DocumentVersionStatus.Approved
                      orderby d.Title
                      select new LibraryDocumentOption(dv.DocumentVersionId, d.Title, dv.VersionNo, dv.FileName))
            .Take(200).ToListAsync(ct);
    }

    /// <summary>Phiên bản tài liệu gắn mới vào hoạt động phải đã duyệt, thuộc tài liệu đang công bố mà người soạn được xem.</summary>
    private async Task<bool> IsSelectableDocumentVersionAsync(int documentVersionId, CancellationToken ct)
    {
        var viewer = await documents.ViewerAsync(ct);
        var visible = documents.Visible(db.Documents.AsNoTracking(), viewer);
        return await db.DocumentVersions.AnyAsync(v => v.DocumentVersionId == documentVersionId
                                                       && v.Status == DocumentVersionStatus.Approved
                                                       && visible.Any(d => d.DocumentId == v.DocumentId), ct);
    }

    /// <summary>
    /// Phát học liệu của hoạt động (hỗ trợ Range để tua video). Quyền: QLĐT, GV phụ trách khóa,
    /// hoặc nhân viên có ghi danh (chưa rút/hủy) vào đúng phiên bản và hoạt động không bị khóa tiên quyết (NFR-S04, BR-11, FR04-03).
    /// </summary>
    [HttpGet("activities/{id:int}/content")]
    public async Task<IActionResult> Content(int id, CancellationToken ct)
    {
        var a = await db.LearningActivities.AsNoTracking().SingleOrDefaultAsync(x => x.ActivityId == id, ct)
                ?? throw new BusinessException("Không tìm thấy hoạt động.", StatusCodes.Status404NotFound);
        var courseId = await db.CourseVersions.Where(v => v.CourseVersionId == a.CourseVersionId).Select(v => v.CourseId).SingleAsync(ct);
        var allowed = scope.IsTrainingManager
                      || await scope.IsCourseInstructorAsync(courseId, ct)
                      || await learning.LearnerCanOpenAsync(a, ct); // ghi danh chưa rút/hủy đúng phiên bản, hoạt động đã mở khóa (FR04-02/03)
        if (!allowed) throw ScopeService.Forbidden();

        string? path = a.ContentPath;
        string? downloadName = null;
        if (a.DocumentVersionId is { } dvId)
        {
            var dv = await db.DocumentVersions.AsNoTracking().SingleAsync(x => x.DocumentVersionId == dvId, ct);
            path = dv.FilePath;
            downloadName = dv.FileName;
        }
        if (path is null || !storage.Exists(path))
            throw new BusinessException("Tệp học liệu không còn trên máy chủ.", StatusCodes.Status404NotFound);

        var result = PhysicalFile(storage.Resolve(path), FileStorage.ContentType(path), enableRangeProcessing: true);
        if (downloadName is not null && !path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) result.FileDownloadName = downloadName;
        return result;
    }

    // ───────── kiểm tra và hỗ trợ ─────────

    private Task<CourseVersion> LoadVersionAsync(int vid, bool forEdit, CancellationToken ct) => access.LoadAsync(vid, forEdit, ct);

    private async Task<Module> LoadModuleAsync(int id, CancellationToken ct)
    {
        var m = await db.Modules.SingleOrDefaultAsync(x => x.ModuleId == id, ct)
                ?? throw new BusinessException("Không tìm thấy chương.", StatusCodes.Status404NotFound);
        await LoadVersionAsync(m.CourseVersionId, forEdit: true, ct);
        return m;
    }

    private Task<LearningActivity> LoadActivityAsync(int id, CancellationToken ct) => access.LoadActivityAsync(id, forEdit: true, ct);

    /// <summary>Kiểm tra và gán cấu hình theo loại; cột không thuộc loại được xóa để thỏa CHECK TypeConfig (C-03).</summary>
    private async Task ApplyAsync(LearningActivity a, SaveActivityRequest r, CancellationToken ct)
    {
        if (!ActivityTypes.All.Contains(r.ActivityType)) throw new BusinessException("Loại hoạt động không hợp lệ.");
        var v = await db.CourseVersions.Include(x => x.Course).SingleAsync(x => x.CourseVersionId == a.CourseVersionId, ct);
        // FR02-06: Self-paced không có buổi học đồng bộ
        if (r.ActivityType == ActivityTypes.Session && v.Course!.DeliveryMode != DeliveryModes.Blended)
            throw new BusinessException("Khóa tự học trực tuyến không có hoạt động buổi học.");

        var previousDocumentVersionId = a.DocumentVersionId;
        a.Title = r.Title.Trim();
        a.Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim();
        a.IsRequired = r.IsRequired;
        a.EstimatedMinutes = r.EstimatedMinutes;
        await ApplyPrerequisiteAsync(a, r.PrerequisiteActivityId, ct);

        // Xóa mọi cấu hình riêng rồi gán lại theo loại
        a.ContentPath = null; a.DocumentVersionId = null; a.VideoDurationSec = null; a.MinWatchPercent = null;
        a.RequireReadConfirm = false; a.TimeLimitMinutes = null; a.MaxAttempts = null; a.Instructions = null;
        a.DueOffsetDays = null; a.AllowResubmit = false; a.PassScore = null; a.RequireAttendance = true;

        switch (r.ActivityType)
        {
            case ActivityTypes.Video:
            case ActivityTypes.Document:
                if ((r.ContentPath is null) == (r.DocumentVersionId is null))
                    throw new BusinessException("Hoạt động cần đúng một học liệu: tệp tải lên hoặc tài liệu từ kho.");
                if (r.ContentPath is not null)
                {
                    var exts = r.ActivityType == ActivityTypes.Video ? VideoExtensions : DocumentExtensions;
                    if (!r.ContentPath.StartsWith($"courses/{v.CourseId}/") || !exts.Contains(Path.GetExtension(r.ContentPath).ToLowerInvariant())
                        || !storage.Exists(r.ContentPath))
                        throw new BusinessException("Tệp học liệu không hợp lệ; hãy tải tệp lên lại.");
                    a.ContentPath = r.ContentPath;
                }
                else
                {
                    // Giữ nguyên tài liệu đã gắn thì không kiểm tra lại (tài liệu có thể đã ngừng công bố — BR-11)
                    if (r.DocumentVersionId != previousDocumentVersionId
                        && !await IsSelectableDocumentVersionAsync(r.DocumentVersionId!.Value, ct))
                        throw new BusinessException("Tài liệu kho phải là phiên bản đã duyệt của tài liệu đang công bố mà bạn được xem.");
                    a.DocumentVersionId = r.DocumentVersionId;
                }
                if (r.ActivityType == ActivityTypes.Video)
                {
                    a.VideoDurationSec = r.VideoDurationSec;
                    a.MinWatchPercent = r.MinWatchPercent ?? 90;
                }
                else a.RequireReadConfirm = r.RequireReadConfirm;
                break;

            case ActivityTypes.Quiz:
                a.PassScore = r.PassScore ?? throw new BusinessException("Quiz cần điểm đạt (0–100).");
                a.TimeLimitMinutes = r.TimeLimitMinutes;
                a.MaxAttempts = r.MaxAttempts;
                break;

            case ActivityTypes.Assignment:
                if (string.IsNullOrWhiteSpace(r.Instructions)) throw new BusinessException("Bài tập cần hướng dẫn nộp bài.");
                a.Instructions = r.Instructions.Trim();
                a.PassScore = r.PassScore ?? throw new BusinessException("Bài tập cần điểm đạt (0–100).");
                a.DueOffsetDays = r.DueOffsetDays;
                a.AllowResubmit = r.AllowResubmit;
                break;

            case ActivityTypes.Session:
                a.RequireAttendance = r.RequireAttendance;
                break;
        }
    }

    /// <summary>Tiên quyết: cùng phiên bản, không phải chính nó, không tạo vòng lặp (FR02-04, C-02).</summary>
    private async Task ApplyPrerequisiteAsync(LearningActivity a, int? prereqId, CancellationToken ct)
    {
        if (prereqId is null)
        {
            a.PrerequisiteActivityId = null;
            return;
        }
        if (prereqId == a.ActivityId) throw new BusinessException("Hoạt động không thể là tiên quyết của chính nó.");
        var chain = await db.LearningActivities.AsNoTracking().Where(x => x.CourseVersionId == a.CourseVersionId)
            .ToDictionaryAsync(x => x.ActivityId, x => x.PrerequisiteActivityId, ct);
        if (!chain.ContainsKey(prereqId.Value)) throw new BusinessException("Hoạt động tiên quyết phải thuộc cùng phiên bản khóa đào tạo.");
        for (int? cur = prereqId, guard = 0; cur is not null && guard < 1000; guard++)
        {
            if (cur == a.ActivityId && a.ActivityId != 0) throw new BusinessException("Điều kiện tiên quyết tạo thành vòng lặp.");
            cur = chain.GetValueOrDefault(cur.Value);
        }
        a.PrerequisiteActivityId = prereqId;
    }

    /// <summary>Xóa hoạt động: bỏ tham chiếu tiên quyết tới chúng và xóa câu hỏi đi kèm.</summary>
    private async Task RemoveActivitiesAsync(int vid, List<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return;
        var dependents = await db.LearningActivities
            .Where(x => x.CourseVersionId == vid && x.PrerequisiteActivityId != null && ids.Contains(x.PrerequisiteActivityId.Value))
            .ToListAsync(ct);
        foreach (var d in dependents) d.PrerequisiteActivityId = null;
        await db.SaveChangesAsync(ct);
        db.Questions.RemoveRange(await db.Questions.Where(q => ids.Contains(q.ActivityId)).ToListAsync(ct));
        db.LearningActivities.RemoveRange(await db.LearningActivities.Where(x => ids.Contains(x.ActivityId)).ToListAsync(ct));
    }

    private async Task RenumberModulesAsync(int vid, CancellationToken ct)
    {
        var list = await db.Modules.Where(x => x.CourseVersionId == vid).OrderBy(x => x.SortOrder).ToListAsync(ct);
        for (var i = 0; i < list.Count; i++) list[i].SortOrder = i + 1;
        await db.SaveChangesAsync(ct);
    }

    private static void Swap<T>(List<T> list, int index, string direction, Action<T, int> setOrder)
    {
        var target = direction switch
        {
            "up" => index - 1,
            "down" => index + 1,
            _ => throw new BusinessException("Hướng di chuyển phải là up hoặc down."),
        };
        if (target < 0 || target >= list.Count) return;
        (list[index], list[target]) = (list[target], list[index]);
        for (var i = 0; i < list.Count; i++) setOrder(list[i], i + 1);
    }

    private static ActivityDto ToDto(LearningActivity a, int questionCount, string? docTitle) =>
        new(a.ActivityId, a.ModuleId, a.Title, a.Description, a.ActivityType, a.IsRequired, a.SortOrder, a.EstimatedMinutes,
            a.PrerequisiteActivityId, a.ContentPath, a.DocumentVersionId, docTitle, a.VideoDurationSec, a.MinWatchPercent,
            a.RequireReadConfirm, a.TimeLimitMinutes, a.MaxAttempts, a.Instructions, a.DueOffsetDays, a.AllowResubmit,
            a.PassScore, a.RequireAttendance, questionCount);
}
