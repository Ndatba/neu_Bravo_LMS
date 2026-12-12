using System.ComponentModel.DataAnnotations;
using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Courses;

public record QuestionDto(int QuestionId, int ActivityId, string QuestionType, string Content,
    List<QuestionOption> Options, int SortOrder, string? Issue);

public record SaveQuestionRequest([Required] string QuestionType, [Required, MaxLength(4000)] string Content,
    [Required] List<QuestionOption> Options);

public record CopyQuestionsRequest(int SourceActivityId, int[]? QuestionIds);

public record QuizSource(int ActivityId, string Title, int CourseId, string CourseCode, string CourseName,
    int VersionNo, string VersionStatus, int QuestionCount);

/// <summary>
/// FR04-08 Câu hỏi bài kiểm tra. Câu hỏi thuộc đúng một quiz; tái sử dụng bằng cách sao chép (cập nhật 1.1).
/// Đây là API soạn (có đáp án) — chỉ QLĐT và GV phụ trách khóa; API làm bài cho học viên (S7) sẽ bỏ isCorrect.
/// </summary>
[ApiController]
[Route("api")]
[Authorize(Roles = $"{RoleCodes.TrainingManager},{RoleCodes.Instructor}")]
public class QuestionsController(AppDbContext db, ScopeService scope, VersionAccess access) : ControllerBase
{
    [HttpGet("activities/{id:int}/questions")]
    public async Task<List<QuestionDto>> List(int id, CancellationToken ct)
    {
        await LoadQuizAsync(id, forEdit: false, ct);
        return (await db.Questions.AsNoTracking().Where(q => q.ActivityId == id).OrderBy(q => q.SortOrder).ToListAsync(ct))
            .Select(ToDto).ToList();
    }

    [HttpPost("activities/{id:int}/questions")]
    public async Task<QuestionDto> Create(int id, SaveQuestionRequest req, CancellationToken ct)
    {
        await LoadQuizAsync(id, forEdit: true, ct);
        var q = new Question { ActivityId = id };
        Apply(q, req);
        q.SortOrder = (await db.Questions.Where(x => x.ActivityId == id).MaxAsync(x => (int?)x.SortOrder, ct) ?? 0) + 1;
        db.Questions.Add(q);
        await db.SaveChangesAsync(ct);
        return ToDto(q);
    }

    [HttpPut("questions/{id:int}")]
    public async Task<QuestionDto> Update(int id, SaveQuestionRequest req, CancellationToken ct)
    {
        var q = await LoadQuestionAsync(id, ct);
        Apply(q, req);
        await db.SaveChangesAsync(ct);
        return ToDto(q);
    }

    [HttpDelete("questions/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var q = await LoadQuestionAsync(id, ct);
        db.Questions.Remove(q);
        await db.SaveChangesAsync(ct);
        await RenumberAsync(q.ActivityId, ct);
        return NoContent();
    }

    [HttpPost("questions/{id:int}/move")]
    public async Task<IActionResult> Move(int id, [FromQuery] string direction, CancellationToken ct)
    {
        var q = await LoadQuestionAsync(id, ct);
        var list = await db.Questions.Where(x => x.ActivityId == q.ActivityId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var i = list.FindIndex(x => x.QuestionId == id);
        var j = direction switch
        {
            "up" => i - 1,
            "down" => i + 1,
            _ => throw new BusinessException("Hướng di chuyển phải là up hoặc down."),
        };
        if (j >= 0 && j < list.Count)
        {
            (list[i], list[j]) = (list[j], list[i]);
            for (var k = 0; k < list.Count; k++) list[k].SortOrder = k + 1;
            await db.SaveChangesAsync(ct);
        }
        return NoContent();
    }

    /// <summary>Sao chép câu hỏi từ một quiz khác (người dùng phải có quyền với khóa nguồn) vào cuối quiz đích.</summary>
    [HttpPost("activities/{id:int}/questions/copy")]
    public async Task<List<QuestionDto>> Copy(int id, CopyQuestionsRequest req, CancellationToken ct)
    {
        if (req.SourceActivityId == id) throw new BusinessException("Chọn một bài kiểm tra khác để sao chép.");
        await LoadQuizAsync(id, forEdit: true, ct);
        await LoadQuizAsync(req.SourceActivityId, forEdit: false, ct);

        var source = db.Questions.AsNoTracking().Where(q => q.ActivityId == req.SourceActivityId);
        if (req.QuestionIds is { Length: > 0 } ids) source = source.Where(q => ids.Contains(q.QuestionId));
        var items = await source.OrderBy(q => q.SortOrder).ToListAsync(ct);
        if (items.Count == 0) throw new BusinessException("Không có câu hỏi nào để sao chép.");

        var order = await db.Questions.Where(x => x.ActivityId == id).MaxAsync(x => (int?)x.SortOrder, ct) ?? 0;
        var copies = items.Select(s => new Question
        {
            ActivityId = id, QuestionType = s.QuestionType, Content = s.Content, OptionsJson = s.OptionsJson, SortOrder = ++order,
        }).ToList();
        db.Questions.AddRange(copies);
        await db.SaveChangesAsync(ct);
        return copies.Select(ToDto).ToList();
    }

    /// <summary>Các quiz người dùng quản lý được (nguồn để sao chép câu hỏi).</summary>
    [HttpGet("quiz-sources")]
    public async Task<List<QuizSource>> Sources([FromQuery] string? q, [FromQuery] int? excludeActivityId, CancellationToken ct)
    {
        var me = scope.UserId;
        var query = from a in db.LearningActivities
                    join v in db.CourseVersions on a.CourseVersionId equals v.CourseVersionId
                    join c in db.Courses on v.CourseId equals c.CourseId
                    where a.ActivityType == ActivityTypes.Quiz
                          && (scope.IsTrainingManager || db.InstructorAssignments.Any(x => x.CourseId == c.CourseId && x.UserId == me))
                    select new { a, v, c, Count = db.Questions.Count(x => x.ActivityId == a.ActivityId) };
        if (excludeActivityId is { } ex) query = query.Where(x => x.a.ActivityId != ex);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.a.Title.Contains(q) || x.c.Code.Contains(q) || x.c.Name.Contains(q));
        return await query.Where(x => x.Count > 0)
            .OrderBy(x => x.c.Code).ThenByDescending(x => x.v.VersionNo).ThenBy(x => x.a.Title).Take(500)
            .Select(x => new QuizSource(x.a.ActivityId, x.a.Title, x.c.CourseId, x.c.Code, x.c.Name, x.v.VersionNo, x.v.Status, x.Count))
            .ToListAsync(ct);
    }

    // ───────── hỗ trợ ─────────

    private async Task<LearningActivity> LoadQuizAsync(int activityId, bool forEdit, CancellationToken ct)
    {
        var a = await access.LoadActivityAsync(activityId, forEdit, ct);
        if (a.ActivityType != ActivityTypes.Quiz) throw new BusinessException("Chỉ bài kiểm tra (QUIZ) mới có câu hỏi.");
        return a;
    }

    private async Task<Question> LoadQuestionAsync(int id, CancellationToken ct)
    {
        var q = await db.Questions.SingleOrDefaultAsync(x => x.QuestionId == id, ct)
                ?? throw new BusinessException("Không tìm thấy câu hỏi.", StatusCodes.Status404NotFound);
        await LoadQuizAsync(q.ActivityId, forEdit: true, ct);
        return q;
    }

    private static void Apply(Question q, SaveQuestionRequest req)
    {
        var options = QuestionRules.Normalize(req.Options ?? []);
        var error = QuestionRules.Validate(req.QuestionType, req.Content, options);
        if (error is not null) throw new BusinessException(error);
        q.QuestionType = req.QuestionType;
        q.Content = req.Content.Trim();
        q.OptionsJson = QuestionRules.ToJson(options);
    }

    private async Task RenumberAsync(int activityId, CancellationToken ct)
    {
        var list = await db.Questions.Where(x => x.ActivityId == activityId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        for (var i = 0; i < list.Count; i++) list[i].SortOrder = i + 1;
        await db.SaveChangesAsync(ct);
    }

    internal static QuestionDto ToDto(Question q)
    {
        var options = QuestionRules.FromJson(q.OptionsJson);
        return new QuestionDto(q.QuestionId, q.ActivityId, q.QuestionType, q.Content, options, q.SortOrder,
            QuestionRules.Validate(q.QuestionType, q.Content, options));
    }
}
