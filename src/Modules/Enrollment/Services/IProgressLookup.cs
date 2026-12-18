namespace Lms.Modules.Enrollment.Services;

/// <summary>Progress facts for one course, supplied by the Progress module later.</summary>
public sealed record CourseProgressSnapshot(
    decimal Percent,
    Guid? LastLessonId,
    DateTimeOffset LastActivityAt,
    DateTimeOffset? CompletedAt);

/// <summary>
/// Batched progress seam. My Learning calls this once per request rather than
/// once per enrollment, keeping cross-module reads cheap and isolated.
/// </summary>
public interface IProgressLookup
{
    Task<IReadOnlyDictionary<Guid, CourseProgressSnapshot>> GetProgressAsync(
        Guid userId,
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default);
}
