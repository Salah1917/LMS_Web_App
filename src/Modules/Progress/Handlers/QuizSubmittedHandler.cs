using Lms.Modules.Progress.Data;
using Lms.Modules.Progress.Domain;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;

namespace Lms.Modules.Progress.Handlers;

/// <summary>
/// Stores quiz submissions reported through the SharedKernel event, keeping the
/// Quizzes module out of Progress's dependency graph.
/// </summary>
public sealed class QuizSubmittedHandler(
    IProgressRepository repository,
    IClock clock) : INotificationHandler<QuizSubmitted>
{
    public async Task Handle(QuizSubmitted notification, CancellationToken cancellationToken)
    {
        if (notification.QuizId is not { } quizId)
        {
            return;
        }

        var existing = await repository.FindQuizResultAsync(
            notification.UserId,
            notification.CourseId,
            quizId,
            cancellationToken);

        if (existing is null)
        {
            var created = QuizResult.Create(
                notification.UserId,
                notification.CourseId,
                quizId,
                notification.Score,
                notification.MaxScore,
                notification.LessonId,
                clock);
            if (created.IsSuccess)
            {
                await repository.AddQuizResultAsync(created.Value, cancellationToken);
            }

            return;
        }

        var updated = existing.RecordResult(notification.Score, notification.MaxScore, clock);
        if (updated.IsSuccess)
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
    }
}