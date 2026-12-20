using Lms.Modules.Progress.Contracts;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Progress;

/// <summary>
/// Public facade for the Progress module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain/persistence types stay private.
/// </summary>
public interface IProgressApi
{
    /// <summary>Marks a lesson completed (true) or un-completes it (false). Idempotent.</summary>
    Task<Result<LessonCompletionResponse>> CompleteLessonAsync(
        Guid userId,
        Guid lessonId,
        bool completed,
        CancellationToken cancellationToken = default);

    /// <summary>Records a playback position and auto-completes at 90% of the lesson duration.</summary>
    Task<Result<UpdatePositionResponse>> UpdatePositionAsync(
        Guid userId,
        Guid lessonId,
        double positionSeconds,
        CancellationToken cancellationToken = default);

    /// <summary>Course progress detail for one course.</summary>
    Task<Result<CourseProgressResponse>> GetCourseProgressAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default);

    /// <summary>Last watched lesson (or first lesson) for resume playback.</summary>
    Task<Result<ContinueCourseResponse>> GetContinueCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Batched progress for many courses in one call, so My Learning can avoid
    /// one query per enrollment.
    /// </summary>
    Task<Result<IReadOnlyDictionary<Guid, CourseProgressBatchEntry>>> GetProgressBatchAsync(
        Guid userId,
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default);
}