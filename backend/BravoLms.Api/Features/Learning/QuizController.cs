using BravoLms.Api.Common;
using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Learning;

public record AttemptSummary(long AttemptId, int AttemptNo, DateTime StartedAt, DateTime? SubmittedAt, decimal? Score, string Status, bool Passed);

public record QuizOverview(
    int EnrollmentId, int ActivityId, string Title, string? Description, decimal? PassScore, int? TimeLimitMinutes, int? MaxAttempts,
    int QuestionCount, decimal? BestScore, bool Passed, int AttemptsUsed, long? OpenAttemptId, string? StartBlock, AttemptSummary[] Attempts);

public record AttemptOption(string Key, string Text);

/// <summary>Câu trong lần làm. <c>IsCorrect</c>/<c>CorrectKeys</c> chỉ có sau khi nộp; <c>CorrectKeys</c> theo PL-02.</summary>
public record AttemptQuestion(int QuestionId, string QuestionType, string Content, AttemptOption[] Options, string[] Selected,
    bool? IsCorrect, string[]? CorrectKeys);

public record AttemptView(
    long AttemptId, int EnrollmentId, int ActivityId, string Title, int AttemptNo, string Status, DateTime StartedAt, DateTime? Deadline,
    DateTime ServerNow, DateTime? SubmittedAt, decimal? Score, decimal? PassScore, bool? Passed, int? CorrectCount, bool ShowCorrectAnswers,
    AttemptQuestion[] Questions);

public record AnswerInput(int QuestionId, string[] Selected);

public record SaveAnswersRequest(AnswerInput[] Answers);

public record SaveAnswersResult(DateTime ServerNow, DateTime? Deadline);

/// <summary>
/// Làm bài kiểm tra (FR04-10, FR04-11, AD04): bắt đầu lần làm (số lượt, không có lần đang mở), đề đã xáo không có đáp án,
/// lưu câu trả lời, nộp có chống trùng, hạn theo giờ máy chủ, kết quả theo PL-02.
/// </summary>
[ApiController]
[Route("api/learn")]
[Authorize(Roles = RoleCodes.Employee)]
public class QuizController(AppDbContext db, LearningService learning, QuizService quiz) : ControllerBase
{
    [HttpGet("{enrollmentId:int}/activities/{activityId:int}/quiz")]
    public async Task<QuizOverview> Overview(int enrollmentId, int activityId, CancellationToken ct)
    {
        await learning.LoadAsync(enrollmentId, ct); // kiểm tra quyền trước khi đóng lần làm quá giờ
        await quiz.ExpireOverdueAsync(DateTime.UtcNow, enrollmentId, activityId, ct);
        var s = await learning.LoadAsync(enrollmentId, ct);
        return await OverviewOf(s, QuizActivity(s, activityId), ct);
    }

    [HttpPost("{enrollmentId:int}/activities/{activityId:int}/quiz/attempts")]
    public async Task<AttemptView> Start(int enrollmentId, int activityId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await learning.LoadAsync(enrollmentId, ct);
        await quiz.ExpireOverdueAsync(now, enrollmentId, activityId, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await learning.LockAsync(enrollmentId, ct);
        var s = await learning.LoadAsync(enrollmentId, ct);
        var a = QuizActivity(s, activityId);
        learning.ActivityFor(s, activityId, forWrite: true);

        var used = await db.QuizAttempts.Where(x => x.EnrollmentId == enrollmentId && x.ActivityId == activityId)
            .Select(x => new { x.AttemptNo, x.Status }).ToListAsync(ct);
        if (AssessmentRules.StartBlock(used.Count, a.MaxAttempts, used.Any(x => x.Status == AttemptStatus.InProgress)) is { } block)
            throw new BusinessException(block, StatusCodes.Status409Conflict, "ATTEMPT_NOT_ALLOWED");
        var questions = await quiz.QuestionsAsync(activityId, ct);
        if (questions.Count == 0) throw new BusinessException("Bài kiểm tra chưa có câu hỏi.", StatusCodes.Status409Conflict);

        var attempt = new QuizAttempt
        {
            EnrollmentId = enrollmentId, ActivityId = activityId, CourseVersionId = s.Enrollment.CourseVersionId,
            AttemptNo = used.Count == 0 ? 1 : used.Max(x => x.AttemptNo) + 1, StartedAt = Clock.UtcNowSeconds(),
            AnswersJson = AssessmentRules.AnswersToJson(AssessmentRules.Shuffle(questions, Random.Shared)),
        };
        db.QuizAttempts.Add(attempt);
        var p = learning.ProgressFor(s, a);
        p.LastAccessAt = now;
        if (p.Status == ProgressStatus.NotStarted) p.Status = ProgressStatus.InProgress;
        await learning.RecomputeAsync(s, now, started: true, ct);
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            throw new BusinessException("Lần làm vừa được tạo từ nơi khác; tải lại trang để tiếp tục.", StatusCodes.Status409Conflict, "ATTEMPT_NOT_ALLOWED");
        }
        return await ViewOf(attempt, a, ct);
    }

    [HttpGet("attempts/{attemptId:long}")]
    public async Task<AttemptView> Get(long attemptId, CancellationToken ct)
    {
        var (attempt, a) = await OwnAttemptAsync(attemptId, ct);
        if (attempt.Status == AttemptStatus.InProgress && AssessmentRules.IsOverdue(DateTime.UtcNow, attempt.StartedAt, a.TimeLimitMinutes))
            await quiz.FinalizeAsync(attempt, AttemptStatus.Expired, DateTime.UtcNow, ct);
        return await ViewOf(attempt, a, ct);
    }

    /// <summary>Lưu câu trả lời (tự lưu khi chọn). Quá hạn → lần làm bị đóng, chấm theo câu đã lưu (409 ATTEMPT_EXPIRED).</summary>
    [HttpPut("attempts/{attemptId:long}/answers")]
    public async Task<SaveAnswersResult> Save(long attemptId, SaveAnswersRequest req, CancellationToken ct)
    {
        var (attempt, a) = await OwnAttemptAsync(attemptId, ct);
        await EnsureOpenAsync(attempt, a, ct);
        await MergeAsync(attempt, req.Answers, ct);
        var saved = await db.QuizAttempts
            .Where(x => x.QuizAttemptId == attemptId && x.Status == AttemptStatus.InProgress)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.AnswersJson, attempt.AnswersJson), ct);
        if (saved == 0) throw Closed();
        return new SaveAnswersResult(DateTime.UtcNow, AssessmentRules.Deadline(attempt.StartedAt, a.TimeLimitMinutes));
    }

    /// <summary>Nộp bài. Gửi lại lần đã nộp trả về đúng kết quả cũ, không chấm lần hai (chống nộp trùng).</summary>
    [HttpPost("attempts/{attemptId:long}/submit")]
    public async Task<AttemptView> Submit(long attemptId, SaveAnswersRequest? req, CancellationToken ct)
    {
        var (attempt, a) = await OwnAttemptAsync(attemptId, ct);
        if (attempt.Status != AttemptStatus.InProgress) return await ViewOf(attempt, a, ct);
        var now = DateTime.UtcNow;
        var overdue = AssessmentRules.IsOverdue(now, attempt.StartedAt, a.TimeLimitMinutes);
        if (!overdue && req?.Answers is { Length: > 0 } answers) await MergeAsync(attempt, answers, ct);
        if (!await quiz.FinalizeAsync(attempt, overdue ? AttemptStatus.Expired : AttemptStatus.Submitted, now, ct))
            attempt = await db.QuizAttempts.AsNoTracking().SingleAsync(x => x.QuizAttemptId == attemptId, ct);
        return await ViewOf(attempt, a, ct);
    }

    // ───────── hỗ trợ ─────────

    private static LearningActivity QuizActivity(LearningState s, int activityId)
    {
        var a = s.Activities.SingleOrDefault(x => x.ActivityId == activityId)
                ?? throw new BusinessException("Hoạt động không thuộc phiên bản bạn đã ghi danh.", StatusCodes.Status404NotFound);
        if (a.ActivityType != ActivityTypes.Quiz) throw new BusinessException("Hoạt động không phải bài kiểm tra.", StatusCodes.Status400BadRequest);
        return a;
    }

    private async Task<(QuizAttempt, LearningActivity)> OwnAttemptAsync(long attemptId, CancellationToken ct)
    {
        var attempt = await db.QuizAttempts.AsNoTracking().SingleOrDefaultAsync(x => x.QuizAttemptId == attemptId, ct)
                      ?? throw new BusinessException("Không tìm thấy lần làm bài.", StatusCodes.Status404NotFound);
        var s = await learning.LoadAsync(attempt.EnrollmentId, ct); // chủ ghi danh, chưa rút/hủy
        return (attempt, QuizActivity(s, attempt.ActivityId));
    }

    private async Task EnsureOpenAsync(QuizAttempt attempt, LearningActivity a, CancellationToken ct)
    {
        if (attempt.Status != AttemptStatus.InProgress) throw Closed();
        if (AssessmentRules.IsOverdue(DateTime.UtcNow, attempt.StartedAt, a.TimeLimitMinutes))
        {
            await quiz.FinalizeAsync(attempt, AttemptStatus.Expired, DateTime.UtcNow, ct);
            throw new BusinessException("Đã hết thời gian làm bài; bài được chấm theo các câu đã lưu.", StatusCodes.Status409Conflict, "ATTEMPT_EXPIRED");
        }
    }

    private static BusinessException Closed() =>
        new("Lần làm này đã nộp hoặc đã hết giờ.", StatusCodes.Status409Conflict, "ATTEMPT_CLOSED");

    private async Task MergeAsync(QuizAttempt attempt, IEnumerable<AnswerInput> answers, CancellationToken ct)
    {
        var questions = (await quiz.QuestionsAsync(attempt.ActivityId, ct)).ToDictionary(q => q.QuestionId);
        var merged = AssessmentRules.Merge(AssessmentRules.ParseAnswers(attempt.AnswersJson),
            answers.Select(x => new AttemptAnswer(x.QuestionId, null, x.Selected ?? [])), questions);
        attempt.AnswersJson = AssessmentRules.AnswersToJson(merged);
    }

    private async Task<QuizOverview> OverviewOf(LearningState s, LearningActivity a, CancellationToken ct)
    {
        var attempts = await db.QuizAttempts.Where(x => x.EnrollmentId == s.Enrollment.EnrollmentId && x.ActivityId == a.ActivityId)
            .OrderBy(x => x.AttemptNo).ToListAsync(ct);
        var count = await db.Questions.CountAsync(q => q.ActivityId == a.ActivityId, ct);
        var best = s.Progress.GetValueOrDefault(a.ActivityId)?.BestScore;
        var open = attempts.FirstOrDefault(x => x.Status == AttemptStatus.InProgress);
        var block = s.LockReason(a.ActivityId)
                    ?? (LearningService.CanRecord(s.Enrollment.Status) ? null : "Lượt ghi danh đã được chốt, chỉ xem lại được kết quả.")
                    ?? (count == 0 ? "Bài kiểm tra chưa có câu hỏi." : null)
                    ?? (open is null ? AssessmentRules.StartBlock(attempts.Count, a.MaxAttempts, false) : null);
        if (block is not null && s.CourseLock is null && s.Exhausted.Contains(a.ActivityId))
            block = $"Bạn đã dùng hết {a.MaxAttempts} lần làm và chưa đạt. Điểm cao nhất {best ?? 0:0.##} được ghi nhận là kết quả của bài này"
                    + (EnrollmentRules.IsActive(s.Enrollment.Status) ? "; bạn vẫn học tiếp được các phần còn lại." : "; lượt học đã kết thúc.");
        return new QuizOverview(s.Enrollment.EnrollmentId, a.ActivityId, a.Title, a.Description, a.PassScore, a.TimeLimitMinutes, a.MaxAttempts,
            count, best, AssessmentRules.Passed(best, a.PassScore), attempts.Count, open?.QuizAttemptId, block,
            attempts.Select(x => new AttemptSummary(x.QuizAttemptId, x.AttemptNo, x.StartedAt, x.SubmittedAt, x.Score, x.Status,
                x.Status != AttemptStatus.InProgress && AssessmentRules.Passed(x.Score, a.PassScore))).ToArray());
    }

    private async Task<AttemptView> ViewOf(QuizAttempt attempt, LearningActivity a, CancellationToken ct)
    {
        var questions = await db.Questions.Where(q => q.ActivityId == a.ActivityId)
            .Select(q => new { q.QuestionId, q.QuestionType, q.Content, q.OptionsJson }).ToDictionaryAsync(q => q.QuestionId, ct);
        var order = AssessmentRules.ParseAnswers(attempt.AnswersJson).Where(x => questions.ContainsKey(x.QuestionId)).ToList();
        var done = attempt.Status != AttemptStatus.InProgress;
        var showCorrect = false;
        if (done)
        {
            var stats = await db.QuizAttempts.Where(x => x.EnrollmentId == attempt.EnrollmentId && x.ActivityId == a.ActivityId)
                .GroupBy(_ => 1).Select(g => new { Count = g.Count(), Best = g.Max(x => x.Score) }).SingleAsync(ct);
            showCorrect = AssessmentRules.ShowCorrectAnswers(stats.Best, a.PassScore, stats.Count, a.MaxAttempts);
        }
        int correctCount = 0;
        var items = order.Select(x =>
        {
            var q = questions[x.QuestionId];
            var options = QuestionRules.FromJson(q.OptionsJson);
            var byKey = options.ToDictionary(o => o.Key);
            var keys = x.Options is { Length: > 0 } ? x.Options.Where(byKey.ContainsKey) : options.Select(o => o.Key);
            bool? correct = null;
            if (done)
            {
                correct = AssessmentRules.IsCorrect(new GradingQuestion(q.QuestionId, q.QuestionType, options), x.Selected);
                if (correct == true) correctCount++;
            }
            return new AttemptQuestion(q.QuestionId, q.QuestionType, q.Content,
                keys.Select(k => new AttemptOption(k, byKey[k].Text)).ToArray(), x.Selected, correct,
                done && showCorrect ? options.Where(o => o.IsCorrect).Select(o => o.Key).ToArray() : null);
        }).ToArray();
        return new AttemptView(attempt.QuizAttemptId, attempt.EnrollmentId, a.ActivityId, a.Title, attempt.AttemptNo, attempt.Status,
            attempt.StartedAt, AssessmentRules.Deadline(attempt.StartedAt, a.TimeLimitMinutes), DateTime.UtcNow, attempt.SubmittedAt,
            attempt.Score, a.PassScore, done ? AssessmentRules.Passed(attempt.Score, a.PassScore) : null, done ? correctCount : null,
            showCorrect, items);
    }
}
