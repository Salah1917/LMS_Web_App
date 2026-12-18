using Lms.Modules.Progress.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Progress.Data;

/// <summary>EF Core implementation of <see cref="IProgressRepository"/>.</summary>
public sealed class ProgressRepository(ProgressDbContext db) : IProgressRepository
{
    public Task<LessonProgress?> FindProgressAsync(
        Guid userId,
        Guid lessonId,
        CancellationToken cancellationToken = default) =>
        db.LessonProgresses.FirstOrDefaultAsync(
            p => p.UserId == userId && p.LessonId == lessonId, cancellationToken);

    public async Task<IReadOnlyList<LessonProgress>> GetProgressByCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var items = await db.LessonProgresses
            .Where(p => p.UserId == userId && p.CourseId == courseId)
            .ToListAsync(cancellationToken);
        return items;
    }

    public async Task AddProgressAsync(LessonProgress progress, CancellationToken cancellationToken = default)
    {
        await db.LessonProgresses.AddAsync(progress, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LessonProgress>> GetProgressByCourseIdsAsync(
        Guid userId,
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default)
    {
        var items = await db.LessonProgresses
            .Where(p => p.UserId == userId && courseIds.Contains(p.CourseId))
            .ToListAsync(cancellationToken);
        return items;
    }

    public async Task<IReadOnlyList<QuizResult>> GetQuizResultsAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var items = await db.QuizResults
            .Where(q => q.UserId == userId && q.CourseId == courseId)
            .ToListAsync(cancellationToken);
        return items;
    }

    public async Task<IReadOnlyList<QuizResult>> GetQuizResultsByCourseIdsAsync(
        Guid userId,
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default)
    {
        var items = await db.QuizResults
            .Where(q => q.UserId == userId && courseIds.Contains(q.CourseId))
            .ToListAsync(cancellationToken);
        return items;
    }

    public Task<QuizResult?> FindQuizResultAsync(
        Guid userId,
        Guid courseId,
        Guid quizId,
        CancellationToken cancellationToken = default) =>
        db.QuizResults.FirstOrDefaultAsync(
            q => q.UserId == userId && q.CourseId == courseId && q.QuizId == quizId, cancellationToken);

    public async Task AddQuizResultAsync(QuizResult result, CancellationToken cancellationToken = default)
    {
        await db.QuizResults.AddAsync(result, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}