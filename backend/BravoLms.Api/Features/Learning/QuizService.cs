using BravoLms.Api.Data;
using BravoLms.Api.Data.Entities;
using BravoLms.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BravoLms.Api.Features.Learning;

/// <summary>
/// Chấm và chốt lần làm quiz (FR04-10, FR04-11), dùng chung cho nộp bài và tiến trình nền đóng lần làm hết giờ.
/// Chống nộp trùng (NFR-D03): chỉ lần cập nhật có điều kiện <c>Status = IN_PROGRESS</c> đầu tiên được ghi điểm.
/// </summary>
public class QuizService(AppDbContext db, LearningService learning)
{
    public async Task<List<GradingQuestion>> QuestionsAsync(int activityId, CancellationToken ct) =>
        (await db.Questions.Where(q => q.ActivityId == activityId).OrderBy(q => q.SortOrder)
            .Select(q => new { q.QuestionId, q.QuestionType, q.OptionsJson }).ToListAsync(ct))
        .Select(q => new GradingQuestion(q.QuestionId, q.QuestionType, QuestionRules.FromJson(q.OptionsJson))).ToList();

    /// <summary>
    /// Chấm theo câu trả lời đã lưu và chốt lần làm với trạng thái <paramref name="finalStatus"/> (SUBMITTED hoặc EXPIRED);
    /// cập nhật <c>BestScore</c> (PL-01), hoàn thành hoạt động khi đạt, xét lại ghi danh. Trả false nếu lần làm đã được chốt trước đó.
    /// </summary>
    public async Task<bool> FinalizeAsync(QuizAttempt attempt, string finalStatus, DateTime now, CancellationToken ct)
    {
        var questions = await QuestionsAsync(attempt.ActivityId, ct);
        var grade = AssessmentRules.Grade(questions, AssessmentRules.ParseAnswers(attempt.AnswersJson));

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await learning.LockAsync(attempt.EnrollmentId, ct);
        var won = await db.QuizAttempts
            .Where(x => x.QuizAttemptId == attempt.QuizAttemptId && x.Status == AttemptStatus.InProgress)
            .ExecuteUpdateAsync(u => u
                .SetProperty(x => x.Status, finalStatus)
                .SetProperty(x => x.Score, grade.Score)
                .SetProperty(x => x.SubmittedAt, now)
                .SetProperty(x => x.AnswersJson, attempt.AnswersJson), ct) == 1;
        if (!won) return false;

        var enrollment = await db.Enrollments.SingleAsync(e => e.EnrollmentId == attempt.EnrollmentId, ct);
        if (LearningService.CanRecord(enrollment.Status))
        {
            var s = await learning.StateOfAsync(enrollment, ct);
            var activity = s.Activities.Single(a => a.ActivityId == attempt.ActivityId);
            var p = learning.ProgressFor(s, activity);
            p.BestScore = p.BestScore is { } best && best >= grade.Score ? best : grade.Score;
            p.LastAccessAt = now;
            if (p.Status == ProgressStatus.NotStarted) p.Status = ProgressStatus.InProgress;
            if (AssessmentRules.Passed(p.BestScore, activity.PassScore)) LearningService.Complete(p, now);
            await learning.RecomputeAsync(s, now, started: true, ct);
            await learning.SaveAsync(ct);
        }
        await tx.CommitAsync(ct);
        attempt.Status = finalStatus;
        attempt.Score = grade.Score;
        attempt.SubmittedAt = now;
        return true;
    }

    /// <summary>Đóng mọi lần làm đã quá hạn (kể cả thời gian chờ) của một hoạt động/ghi danh, hoặc toàn hệ thống khi không lọc.</summary>
    public async Task<int> ExpireOverdueAsync(DateTime now, int? enrollmentId, int? activityId, CancellationToken ct)
    {
        var open = await db.QuizAttempts
            .Where(x => x.Status == AttemptStatus.InProgress
                        && (enrollmentId == null || x.EnrollmentId == enrollmentId)
                        && (activityId == null || x.ActivityId == activityId))
            .Join(db.LearningActivities, x => x.ActivityId, a => a.ActivityId, (x, a) => new { x, a.TimeLimitMinutes })
            .Where(r => r.TimeLimitMinutes != null)
            .ToListAsync(ct);
        var n = 0;
        foreach (var r in open.Where(r => AssessmentRules.IsOverdue(now, r.x.StartedAt, r.TimeLimitMinutes)))
        {
            if (await FinalizeAsync(r.x, AttemptStatus.Expired, now, ct)) n++;
        }
        return n;
    }
}

/// <summary>Tiến trình nền: mỗi phút đóng các lần làm quiz quá giờ (người học tắt trình duyệt giữa chừng), chấm theo câu đã lưu.</summary>
public class QuizExpiry(IServiceScopeFactory scopes, ILogger<QuizExpiry> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var quiz = scope.ServiceProvider.GetRequiredService<QuizService>();
                var n = await quiz.ExpireOverdueAsync(DateTime.UtcNow, null, null, stoppingToken);
                if (n > 0) logger.LogInformation("Đã đóng {Count} lần làm quiz quá giờ", n);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Không đóng được lần làm quiz quá giờ");
            }
        }
    }
}
