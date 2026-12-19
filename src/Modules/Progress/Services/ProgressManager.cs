using Lms.Modules.Progress.Contracts;
using Lms.Modules.Progress.Data;
using Lms.Modules.Progress.Domain;
using Lms.Modules.Progress.Services;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Progress.Services;

/// <summary>
/// Application facade for progress. Enforces enrollment through a seam, derives
/// course percentages from non-deleted lessons, and publishes completion events.
/// </summary>
public sealed class ProgressManager(
    IProgressRepository repository,
    ICourseLessonCatalog catalog,
    IEnrollmentAccess enrollmentAccess,
    IProgressBuffer buffer,
    IPublisher publisher,
    IClock clock,
    IOptions<ProgressOptions> options,
    ILogger<ProgressManager> logger) : IProgressApi, IProgressWriter
{
    private readonly ILogger<ProgressManager> _logger = logger;
    public async Task<Result<LessonCompletionResponse>> CompleteLessonAsync(
        Guid userId,
        Guid lessonId,
        bool completed,
        CancellationToken cancellationToken = default)
    {
        var lesson = await catalog.FindLessonAsync(lessonId, cancellationToken);
        if (lesson is null)
        {
            return Fail<LessonCompletionResponse>("lesson_not_found", "The lesson was not found.", ErrorType.NotFound);
        }

        if (!await enrollmentAccess.CanAccessCourseAsync(userId, lesson.CourseId, cancellationToken))
        {
            _logger.LogWarning("User {UserId} attempted to complete lesson {LessonId} without course access", userId, lessonId);
            return Fail<LessonCompletionResponse>("not_enrolled", "You do not have access to this course.", ErrorType.Forbidden);
        }

        var existing = await repository.FindProgressAsync(userId, lessonId, cancellationToken);
        if (existing is null)
        {
            if (!completed)
            {
                var empty = await CalculateAsync(userId, lesson.CourseId, cancellationToken);
                return Success(new LessonCompletionResponse(
                    lesson.LessonId,
                    lesson.CourseId,
                    false,
                    empty.Percent,
                    null));
            }

            var created = LessonProgress.Create(
                userId,
                lessonId,
                lesson.CourseId,
                lesson.DurationSeconds,
                clock);
            if (!created.IsSuccess)
            {
                return Fail<LessonCompletionResponse>(created.Error!);
            }

            var progress = created.Value;
            var createdBeforePercent = await GetPercentAsync(userId, lesson.CourseId, cancellationToken);
            var marked = progress.MarkComplete(clock);
            if (!marked.IsSuccess)
            {
                return Fail<LessonCompletionResponse>(marked.Error!);
            }

            await repository.AddProgressAsync(progress, cancellationToken);
            var after = await CalculateAsync(userId, lesson.CourseId, cancellationToken);
            await PublishLessonCompletedAsync(progress, after.Percent, cancellationToken);

            _logger.LogInformation("Lesson {LessonId} marked complete for user {UserId}, course progress {Percent}%", lessonId, userId, after.Percent);

            if (after.Percent >= 100m && createdBeforePercent < 100m)
            {
                await PublishCourseCompletedAsync(userId, lesson.CourseId, after.Percent, cancellationToken);
            }

            return Success(new LessonCompletionResponse(
                lesson.LessonId,
                lesson.CourseId,
                true,
                after.Percent,
                progress.CompletedAt));
        }

        if (completed)
        {
            if (existing.IsCompleted)
            {
                var current = await CalculateAsync(userId, lesson.CourseId, cancellationToken);
                return Success(new LessonCompletionResponse(
                    lesson.LessonId,
                    lesson.CourseId,
                    true,
                    current.Percent,
                    existing.CompletedAt));
            }

            var beforePercent = await GetPercentAsync(userId, lesson.CourseId, cancellationToken);
            var marked = existing.MarkComplete(clock);
            if (!marked.IsSuccess)
            {
                return Fail<LessonCompletionResponse>(marked.Error!);
            }

            await repository.SaveChangesAsync(cancellationToken);
            var after = await CalculateAsync(userId, lesson.CourseId, cancellationToken);
            await PublishLessonCompletedAsync(existing, after.Percent, cancellationToken);

            if (after.Percent >= 100m && beforePercent < 100m)
            {
                await PublishCourseCompletedAsync(userId, lesson.CourseId, after.Percent, cancellationToken);
            }

            return Success(new LessonCompletionResponse(
                lesson.LessonId,
                lesson.CourseId,
                true,
                after.Percent,
                existing.CompletedAt));
        }

        var beforeIncomplete = await GetPercentAsync(userId, lesson.CourseId, cancellationToken);
        var unmarked = existing.MarkIncomplete(clock);
        if (!unmarked.IsSuccess)
        {
            return Fail<LessonCompletionResponse>(unmarked.Error!);
        }

        await repository.SaveChangesAsync(cancellationToken);
        var afterUncomplete = await CalculateAsync(userId, lesson.CourseId, cancellationToken);
        return Success(new LessonCompletionResponse(
            lesson.LessonId,
            lesson.CourseId,
            false,
            afterUncomplete.Percent,
            null));
    }

    public async Task<Result<UpdatePositionResponse>> UpdatePositionAsync(
        Guid userId,
        Guid lessonId,
        double positionSeconds,
        CancellationToken cancellationToken = default)
    {
        var lesson = await catalog.FindLessonAsync(lessonId, cancellationToken);
        if (lesson is null)
        {
            return Fail<UpdatePositionResponse>("lesson_not_found", "The lesson was not found.", ErrorType.NotFound);
        }

        if (!await enrollmentAccess.CanAccessCourseAsync(userId, lesson.CourseId, cancellationToken))
        {
            return Fail<UpdatePositionResponse>("not_enrolled", "You do not have access to this course.", ErrorType.Forbidden);
        }

        var existing = await repository.FindProgressAsync(userId, lessonId, cancellationToken);
        if (existing is null)
        {
            if (!options.Value.FlushPositionsImmediately)
            {
                buffer.Track(new ProgressPositionUpdate(
                    userId,
                    lessonId,
                    lesson.CourseId,
                    positionSeconds,
                    lesson.DurationSeconds));
                return Success(new UpdatePositionResponse(lessonId, lesson.CourseId, positionSeconds, false));
            }

            var created = LessonProgress.Create(
                userId,
                lessonId,
                lesson.CourseId,
                lesson.DurationSeconds,
                clock);
            if (!created.IsSuccess)
            {
                return Fail<UpdatePositionResponse>(created.Error!);
            }

            var progress = created.Value;
            var createdBeforePercent = await GetPercentAsync(userId, lesson.CourseId, cancellationToken);
            var createdUpdateResult = progress.UpdatePosition(
                positionSeconds,
                lesson.DurationSeconds,
                LessonProgress.DefaultCompletionThreshold,
                clock);
            if (!createdUpdateResult.IsSuccess)
            {
                return Fail<UpdatePositionResponse>(createdUpdateResult.Error!);
            }

            await repository.AddProgressAsync(progress, cancellationToken);
            if (progress.IsCompleted)
            {
                var after = await CalculateAsync(userId, lesson.CourseId, cancellationToken);
                await PublishLessonCompletedAsync(progress, after.Percent, cancellationToken);
                if (after.Percent >= 100m && createdBeforePercent < 100m)
                {
                    await PublishCourseCompletedAsync(userId, lesson.CourseId, after.Percent, cancellationToken);
                }
            }

            return Success(new UpdatePositionResponse(
                lessonId,
                lesson.CourseId,
                progress.PositionSeconds,
                progress.IsCompleted));
        }

        var wasCompleted = existing.IsCompleted;
        var beforePercent = await GetPercentAsync(userId, lesson.CourseId, cancellationToken);

        var updateResult = existing.UpdatePosition(
            positionSeconds,
            lesson.DurationSeconds,
            LessonProgress.DefaultCompletionThreshold,
            clock);
        if (!updateResult.IsSuccess)
        {
            return Fail<UpdatePositionResponse>(updateResult.Error!);
        }

        if (existing.IsCompleted && !wasCompleted)
        {
            await repository.SaveChangesAsync(cancellationToken);
            var after = await CalculateAsync(userId, lesson.CourseId, cancellationToken);
            await PublishLessonCompletedAsync(existing, after.Percent, cancellationToken);
            if (after.Percent >= 100m && beforePercent < 100m)
            {
                await PublishCourseCompletedAsync(userId, lesson.CourseId, after.Percent, cancellationToken);
            }

            return Success(new UpdatePositionResponse(
                lessonId,
                lesson.CourseId,
                existing.PositionSeconds,
                true));
        }

        if (options.Value.FlushPositionsImmediately || existing.IsCompleted)
        {
            await repository.SaveChangesAsync(cancellationToken);
            return Success(new UpdatePositionResponse(
                lessonId,
                lesson.CourseId,
                existing.PositionSeconds,
                existing.IsCompleted));
        }

        buffer.Track(new ProgressPositionUpdate(
            userId,
            lessonId,
            lesson.CourseId,
            existing.PositionSeconds,
            existing.DurationSeconds));

        return Success(new UpdatePositionResponse(
            lessonId,
            lesson.CourseId,
            existing.PositionSeconds,
            existing.IsCompleted));
    }

    public async Task<Result<CourseProgressResponse>> GetCourseProgressAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        if (!await enrollmentAccess.CanAccessCourseAsync(userId, courseId, cancellationToken))
        {
            return Fail<CourseProgressResponse>("not_enrolled", "You do not have access to this course.", ErrorType.Forbidden);
        }

        var lessons = await catalog.GetLessonsAsync(courseId, cancellationToken);
        if (lessons.Count == 0)
        {
            return Fail<CourseProgressResponse>("course_not_found", "The course was not found.", ErrorType.NotFound);
        }

        var calculation = await CalculateAsync(userId, courseId, cancellationToken);
        return Success(new CourseProgressResponse(
            courseId,
            calculation.Percent,
            calculation.CompletedLessonIds,
            calculation.QuizResults.Select(MapQuiz).ToList(),
            null,
            calculation.LastActivityAt));
    }

    public async Task<Result<ContinueCourseResponse>> GetContinueCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        if (!await enrollmentAccess.CanAccessCourseAsync(userId, courseId, cancellationToken))
        {
            return Fail<ContinueCourseResponse>("not_enrolled", "You do not have access to this course.", ErrorType.Forbidden);
        }

        var progresses = await repository.GetProgressByCourseAsync(userId, courseId, cancellationToken);
        var lessons = await catalog.GetLessonsAsync(courseId, cancellationToken);
        if (lessons.Count == 0)
        {
            return Fail<ContinueCourseResponse>("course_not_found", "The course was not found.", ErrorType.NotFound);
        }

        var lessonIds = lessons.Select(lesson => lesson.LessonId).ToHashSet();
        var last = progresses
            .Where(progress => lessonIds.Contains(progress.LessonId))
            .OrderByDescending(progress => progress.LastActivityAt)
            .FirstOrDefault();
        if (last is not null)
        {
            return Success(new ContinueCourseResponse(last.LessonId, last.PositionSeconds));
        }

        var first = lessons[0];
        return Success(new ContinueCourseResponse(first.LessonId, 0));
    }

    public async Task<Result<IReadOnlyDictionary<Guid, CourseProgressBatchEntry>>> GetProgressBatchAsync(
        Guid userId,
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default)
    {
        var distinctCourseIds = courseIds.Distinct().ToList();
        if (distinctCourseIds.Count == 0)
        {
            return Success<IReadOnlyDictionary<Guid, CourseProgressBatchEntry>>(
                new Dictionary<Guid, CourseProgressBatchEntry>());
        }

        var lessonsByCourse = await catalog.GetLessonsByCoursesAsync(distinctCourseIds, cancellationToken);
        var progresses = await repository.GetProgressByCourseIdsAsync(userId, distinctCourseIds, cancellationToken);
        var quizzes = await repository.GetQuizResultsByCourseIdsAsync(userId, distinctCourseIds, cancellationToken);

        var progressesByCourse = progresses.GroupBy(p => p.CourseId).ToDictionary(g => g.Key, g => g.ToList());
        var quizzesByCourse = quizzes.GroupBy(q => q.CourseId).ToDictionary(g => g.Key, g => g.ToList());

        var result = new Dictionary<Guid, CourseProgressBatchEntry>(distinctCourseIds.Count);
        foreach (var courseId in distinctCourseIds)
        {
            var lessons = lessonsByCourse.TryGetValue(courseId, out var courseLessons)
                ? courseLessons
                : [];
            var courseProgresses = progressesByCourse.TryGetValue(courseId, out var items)
                ? items
                : [];
            var courseQuizzes = quizzesByCourse.TryGetValue(courseId, out var quizItems)
                ? quizItems
                : [];

            var calculation = Calculate(userId, courseId, lessons, courseProgresses, courseQuizzes);
            result[courseId] = new CourseProgressBatchEntry(
                courseId,
                calculation.Percent,
                calculation.LastLessonId,
                calculation.LastActivityAt,
                calculation.CompletedAt);
        }

        return Success<IReadOnlyDictionary<Guid, CourseProgressBatchEntry>>(result);
    }

    public async Task ApplyPositionUpdateAsync(ProgressPositionUpdate update, CancellationToken cancellationToken = default)
    {
        var lesson = await catalog.FindLessonAsync(update.LessonId, cancellationToken);
        if (lesson is null)
        {
            return;
        }

        var existing = await repository.FindProgressAsync(update.UserId, update.LessonId, cancellationToken);
        if (existing is null)
        {
            var created = LessonProgress.Create(
                update.UserId,
                update.LessonId,
                update.CourseId,
                update.DurationSeconds,
                clock);
            if (!created.IsSuccess)
            {
                return;
            }

            var progress = created.Value;
            var createdUpdateResult = progress.UpdatePosition(
                update.PositionSeconds,
                update.DurationSeconds,
                LessonProgress.DefaultCompletionThreshold,
                clock);
            if (!createdUpdateResult.IsSuccess)
            {
                return;
            }

            await repository.AddProgressAsync(progress, cancellationToken);
            if (progress.IsCompleted)
            {
                var after = await CalculateAsync(update.UserId, update.CourseId, cancellationToken);
                await PublishLessonCompletedAsync(progress, after.Percent, cancellationToken);
                if (after.Percent >= 100m)
                {
                    await PublishCourseCompletedAsync(update.UserId, update.CourseId, after.Percent, cancellationToken);
                }
            }

            return;
        }

        var wasCompleted = existing.IsCompleted;
        var beforePercent = await GetPercentAsync(update.UserId, update.CourseId, cancellationToken);
        var updateResult = existing.UpdatePosition(
            update.PositionSeconds,
            update.DurationSeconds,
            LessonProgress.DefaultCompletionThreshold,
            clock);
        if (!updateResult.IsSuccess)
        {
            return;
        }

        if (existing.IsCompleted && !wasCompleted)
        {
            await repository.SaveChangesAsync(cancellationToken);
            var after = await CalculateAsync(update.UserId, update.CourseId, cancellationToken);
            await PublishLessonCompletedAsync(existing, after.Percent, cancellationToken);
            if (after.Percent >= 100m && beforePercent < 100m)
            {
                await PublishCourseCompletedAsync(update.UserId, update.CourseId, after.Percent, cancellationToken);
            }

            return;
        }

        await repository.SaveChangesAsync(cancellationToken);
    }

    private async Task<CourseProgressCalculation> CalculateAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var lessons = await catalog.GetLessonsAsync(courseId, cancellationToken);
        var progresses = await repository.GetProgressByCourseAsync(userId, courseId, cancellationToken);
        var quizzes = await repository.GetQuizResultsAsync(userId, courseId, cancellationToken);
        return Calculate(userId, courseId, lessons, progresses, quizzes);
    }

    private static CourseProgressCalculation Calculate(
        Guid userId,
        Guid courseId,
        IReadOnlyList<CourseLessonInfo> lessons,
        IReadOnlyList<LessonProgress> progresses,
        IReadOnlyList<QuizResult> quizzes)
    {
        var order = lessons
            .Select((lesson, index) => (lesson.LessonId, index))
            .ToDictionary(x => x.LessonId, x => x.index);

        var validProgresses = progresses
            .Where(progress => order.ContainsKey(progress.LessonId))
            .ToList();

        var completedIds = validProgresses
            .Where(progress => progress.IsCompleted)
            .OrderBy(progress => order[progress.LessonId])
            .Select(progress => progress.LessonId)
            .ToList();

        var percent = lessons.Count == 0
            ? 0m
            : Math.Round((decimal)completedIds.Count / lessons.Count * 100m, 2);

        var lastActivity = validProgresses
            .Select(progress => progress.LastActivityAt)
            .Concat(quizzes.Select(quiz => quiz.CompletedAt))
            .DefaultIfEmpty(DateTimeOffset.UnixEpoch)
            .Max();

        var lastLessonId = validProgresses
            .OrderByDescending(progress => progress.LastActivityAt)
            .Select(progress => (Guid?)progress.LessonId)
            .FirstOrDefault();

        DateTimeOffset? completedAt = null;
        if (percent >= 100m)
        {
            completedAt = validProgresses
                .Where(progress => progress.IsCompleted && progress.CompletedAt.HasValue)
                .Select(progress => progress.CompletedAt)
                .Max();
        }

        return new CourseProgressCalculation(
            percent,
            completedIds,
            quizzes,
            lastLessonId,
            lastActivity,
            completedAt);
    }

    private async Task<decimal> GetPercentAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var calculation = await CalculateAsync(userId, courseId, cancellationToken);
        return calculation.Percent;
    }

    private static QuizResultResponse MapQuiz(QuizResult quiz) =>
        new(quiz.QuizId, quiz.LessonId, quiz.Score, quiz.MaxScore, quiz.CompletedAt);

    private Task PublishLessonCompletedAsync(
        LessonProgress progress,
        decimal percent,
        CancellationToken cancellationToken) =>
        publisher.Publish(new LessonCompleted(
            progress.UserId,
            progress.CourseId,
            progress.LessonId,
            percent,
            clock.UtcNow), cancellationToken);

    private Task PublishCourseCompletedAsync(
        Guid userId,
        Guid courseId,
        decimal percent,
        CancellationToken cancellationToken) =>
        publisher.Publish(new CourseCompleted(
            userId,
            courseId,
            percent,
            clock.UtcNow), cancellationToken);

    private static Result<T> Fail<T>(Error error) => Result<T>.Failure(error);

    private static Result<T> Success<T>(T value) => Result<T>.Success(value);

    private static Result<T> Fail<T>(string code, string description, ErrorType type = ErrorType.Failure) =>
        Result<T>.Failure(new Error(code, description, type));

    private static Result Fail(Error error) => Result.Failure(error);

    private sealed record CourseProgressCalculation(
        decimal Percent,
        IReadOnlyList<Guid> CompletedLessonIds,
        IReadOnlyList<QuizResult> QuizResults,
        Guid? LastLessonId,
        DateTimeOffset LastActivityAt,
        DateTimeOffset? CompletedAt);
}