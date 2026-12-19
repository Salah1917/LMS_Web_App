using Lms.Modules.Quizzes.Domain;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Quizzes.Data;

public interface IQuizRepository
{
    Task<Quiz?> FindQuizAsync(Guid quizId, CancellationToken cancellationToken = default);
    Task<Quiz?> FindQuizWithLatestVersionAsync(Guid quizId, CancellationToken cancellationToken = default);
    Task<QuizVersion?> FindLatestVersionAsync(Guid quizId, CancellationToken cancellationToken = default);
    Task<QuizVersion?> FindVersionByIdAsync(Guid versionId, CancellationToken cancellationToken = default);
    Task<QuizAttempt?> FindAttemptAsync(Guid attemptId, CancellationToken cancellationToken = default);
    Task<QuizAttempt?> FindInProgressAttemptAsync(Guid quizId, Guid userId, CancellationToken cancellationToken = default);
    Task<int> CountAttemptsAsync(Guid quizId, Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<QuizAttempt>> GetAttemptsForQuizAsync(Guid quizId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<QuizAttempt>> GetAttemptsForUserAsync(Guid quizId, Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetQuizIdsByCourseAsync(Guid courseId, CancellationToken cancellationToken = default);
    Task AddQuizAsync(Quiz quiz, CancellationToken cancellationToken = default);
    Task AddAttemptAsync(QuizAttempt attempt, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
