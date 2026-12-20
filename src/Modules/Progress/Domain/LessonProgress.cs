using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Progress.Domain;

/// <summary>
/// Per-user progress for one lesson: playback position, completion state and
/// activity timestamp. Unique per (user, lesson); course progress is derived
/// from these rows plus the course lesson catalog.
/// </summary>
public sealed class LessonProgress : Entity<Guid>
{
    public const double DefaultCompletionThreshold = 0.90;
    public const int MaxDurationSeconds = 10_000_000;

    // EF Core constructor
    private LessonProgress() : base(Guid.Empty)
    {
    }

    private LessonProgress(
        Guid id,
        Guid userId,
        Guid lessonId,
        Guid courseId,
        double durationSeconds,
        DateTimeOffset now)
        : base(id)
    {
        UserId = userId;
        LessonId = lessonId;
        CourseId = courseId;
        DurationSeconds = durationSeconds;
        PositionSeconds = 0;
        CompletedAt = null;
        LastActivityAt = now;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid UserId { get; private set; }
    public Guid LessonId { get; private set; }
    public Guid CourseId { get; private set; }
    public double PositionSeconds { get; private set; }
    public double DurationSeconds { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset LastActivityAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public bool IsCompleted => CompletedAt.HasValue;

    public static Result<LessonProgress> Create(
        Guid userId,
        Guid lessonId,
        Guid courseId,
        double durationSeconds,
        IClock? clock = null)
    {
        if (userId == Guid.Empty)
        {
            return Fail<LessonProgress>("user_id_required", "A user id is required.");
        }
        if (lessonId == Guid.Empty)
        {
            return Fail<LessonProgress>("lesson_id_required", "A lesson id is required.");
        }
        if (courseId == Guid.Empty)
        {
            return Fail<LessonProgress>("course_id_required", "A course id is required.");
        }
        if (double.IsNaN(durationSeconds) || double.IsInfinity(durationSeconds) || durationSeconds < 0)
        {
            return Fail<LessonProgress>("duration_invalid", "Lesson duration cannot be negative or non-finite.");
        }
        if (durationSeconds > MaxDurationSeconds)
        {
            return Fail<LessonProgress>("duration_too_long", $"Lesson duration cannot exceed {MaxDurationSeconds} seconds.");
        }

        clock ??= new SystemClock();
        var now = clock.UtcNow;
        return Result<LessonProgress>.Success(
            new LessonProgress(Guid.NewGuid(), userId, lessonId, courseId, durationSeconds, now));
    }

    /// <summary>
    /// Records a playback position. Automatically completes the lesson once the
    /// position reaches the configured threshold (90% by default) of its duration.
    /// </summary>
    public Result UpdatePosition(
        double positionSeconds,
        double? durationSeconds = null,
        double completionThreshold = DefaultCompletionThreshold,
        IClock? clock = null)
    {
        if (double.IsNaN(positionSeconds) || double.IsInfinity(positionSeconds) || positionSeconds < 0)
        {
            return Fail("position_invalid", "Position seconds must be a finite, non-negative number.");
        }
        if (completionThreshold is <= 0 or > 1)
        {
            return Fail("completion_threshold_invalid", "Completion threshold must be greater than zero and at most one.");
        }

        var duration = durationSeconds ?? DurationSeconds;
        if (double.IsNaN(duration) || double.IsInfinity(duration) || duration < 0)
        {
            return Fail("duration_invalid", "Lesson duration cannot be negative or non-finite.");
        }
        if (duration > MaxDurationSeconds)
        {
            return Fail("duration_too_long", $"Lesson duration cannot exceed {MaxDurationSeconds} seconds.");
        }

        clock ??= new SystemClock();
        var now = clock.UtcNow;

        if (duration > 0 && positionSeconds > duration)
        {
            positionSeconds = duration;
        }

        PositionSeconds = positionSeconds;
        DurationSeconds = duration;
        LastActivityAt = now;
        UpdatedAt = now;

        if (duration > 0 &&
            CompletedAt is null &&
            positionSeconds >= duration * completionThreshold)
        {
            CompletedAt = now;
        }

        return Result.Success();
    }

    public Result MarkComplete(IClock? clock = null)
    {
        if (CompletedAt.HasValue)
        {
            return Result<LessonProgress>.Success();
        }

        clock ??= new SystemClock();
        var now = clock.UtcNow;
        CompletedAt = now;
        UpdatedAt = now;
        return Result.Success();
    }

    public Result MarkIncomplete(IClock? clock = null)
    {
        if (!CompletedAt.HasValue)
        {
            return Result<LessonProgress>.Success();
        }

        clock ??= new SystemClock();
        var now = clock.UtcNow;
        CompletedAt = null;
        UpdatedAt = now;
        return Result.Success();
    }

    private static Result<T> Fail<T>(string code, string description) =>
        Result<T>.Failure(new Error(code, description, ErrorType.Validation));

    private static Result Fail(string code, string description) =>
        Result.Failure(new Error(code, description, ErrorType.Validation));
}