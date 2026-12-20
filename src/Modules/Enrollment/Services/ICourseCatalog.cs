namespace Lms.Modules.Enrollment.Services;

/// <summary>Course metadata needed for enrollment and access decisions.</summary>
public sealed record CourseAccessInfo(
    Guid CourseId,
    Guid InstructorId,
    string Title,
    string? Slug,
    string? ThumbnailUrl,
    decimal Price,
    string Currency,
    bool IsPublished,
    bool IncludedInSubscription);

/// <summary>
/// Clean seam over the Courses module. No direct project or table reference is
/// taken; the host adapter can source this from <c>ICoursesApi</c> later.
/// </summary>
public interface ICourseCatalog
{
    Task<CourseAccessInfo?> GetAsync(Guid courseId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CourseAccessInfo>> GetManyAsync(
        IReadOnlyList<Guid> courseIds,
        CancellationToken cancellationToken = default);
}
