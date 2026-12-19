using Lms.Modules.Quizzes.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Quizzes.Data;

public sealed class QuizRepository(QuizzesDbContext db) : IQuizRepository
{
    public Task<Quiz?> FindQuizAsync(Guid quizId, CancellationToken cancellationToken = default) =>
        db.Quizzes.FirstOrDefaultAsync(q => q.Id == quizId, cancellationToken);

    public Task<Quiz?> FindQuizWithLatestVersionAsync(Guid quizId, CancellationToken cancellationToken = default) =>
        db.Quizzes
            .Include(q => q.Versions)
                .ThenInclude(v => v.Questions)
                    .ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == quizId, cancellationToken);

    public async Task<QuizVersion?> FindLatestVersionAsync(Guid quizId, CancellationToken cancellationToken = default) =>
        await db.QuizVersions
            .Include(v => v.Questions)
                .ThenInclude(q => q.Options)
            .Where(v => v.QuizId == quizId)
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<QuizVersion?> FindVersionByIdAsync(Guid versionId, CancellationToken cancellationToken = default) =>
        db.QuizVersions
            .Include(v => v.Questions)
                .ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(v => v.Id == versionId, cancellationToken);

    public Task<QuizAttempt?> FindAttemptAsync(Guid attemptId, CancellationToken cancellationToken = default) =>
        db.QuizAttempts
            .Include(a => a.Answers)
            .FirstOrDefaultAsync(a => a.Id == attemptId, cancellationToken);

    public Task<QuizAttempt?> FindInProgressAttemptAsync(Guid quizId, Guid userId, CancellationToken cancellationToken = default) =>
        db.QuizAttempts
            .Include(a => a.Answers)
            .Where(a => a.QuizId == quizId && a.UserId == userId && a.Status == QuizAttemptStatus.InProgress)
            .OrderByDescending(a => a.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountAttemptsAsync(Guid quizId, Guid userId, CancellationToken cancellationToken = default) =>
        db.QuizAttempts.CountAsync(a => a.QuizId == quizId && a.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<QuizAttempt>> GetAttemptsForQuizAsync(Guid quizId, CancellationToken cancellationToken = default) =>
        await db.QuizAttempts.AsNoTracking().Where(a => a.QuizId == quizId).OrderByDescending(a => a.StartedAt).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<QuizAttempt>> GetAttemptsForUserAsync(Guid quizId, Guid userId, CancellationToken cancellationToken = default) =>
        await db.QuizAttempts.AsNoTracking().Where(a => a.QuizId == quizId && a.UserId == userId).OrderByDescending(a => a.StartedAt).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetQuizIdsByCourseAsync(Guid courseId, CancellationToken cancellationToken = default) =>
        await db.Quizzes.AsNoTracking().Where(q => q.CourseId == courseId).Select(q => q.Id).ToListAsync(cancellationToken);

    public async Task AddQuizAsync(Quiz quiz, CancellationToken cancellationToken = default) => await db.Quizzes.AddAsync(quiz, cancellationToken);
    public async Task AddAttemptAsync(QuizAttempt attempt, CancellationToken cancellationToken = default) => await db.QuizAttempts.AddAsync(attempt, cancellationToken);
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}
