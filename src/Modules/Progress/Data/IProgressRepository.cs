using Lms.Modules.Progress.Domain;

namespace Lms.Modules.Progress.Data;

/// <summary>
/// Persistence seam for progress aggregates. Implementations keep module tables
/// private; the application layer depends only on this interface.
/// </summary>
public interface IProgressRepository
{
    Task<LessonProgress?> FindProgressAsync(
        Guid userId,
        Guid lessonId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LessonProgress>> GetProgressByCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LessonProgress>> GetProgressByCourseIdsAsync(
        Guid userId,
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default);

    Task AddProgressAsync(LessonProgress progress, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<QuizResult>> GetQuizResultsAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<QuizResult>> GetQuizResultsByCourseIdsAsync(
        Guid userId,
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default);

    Task<QuizResult?> FindQuizResultAsync(
        Guid userId,
        Guid courseId,
        Guid quizId,
        CancellationToken cancellationToken = default);

    Task AddQuizResultAsync(QuizResult result, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}