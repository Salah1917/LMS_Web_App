using Lms.Modules.Analytics.Contracts;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Analytics;

/// <summary>
/// Public facade for the Analytics module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain/application/infrastructure types stay
/// private.
/// </summary>
public interface IAnalyticsApi
{
    /// <summary>Instructor analytics overview for the given instructor.</summary>
    Task<Result<InstructorOverviewResponse>> GetInstructorOverviewAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Course analytics for a date range (<c>?from=&amp;to=</c>). Owners only.
    /// </summary>
    Task<Result<CourseAnalyticsResponse>> GetCourseAnalyticsAsync(
        Guid instructorId,
        Guid courseId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Paginated student list for a course. Owners only.
    /// </summary>
    Task<Result<StudentListResponse>> GetCourseStudentsAsync(
        Guid instructorId,
        Guid courseId,
        string? search,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Admin platform stats. Admins only.</summary>
    Task<Result<AdminPlatformStatsResponse>> GetAdminPlatformStatsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Exports all students in a course to CSV. Owners only.</summary>
    Task<Result<string>> ExportCourseStudentsToCsvAsync(
        Guid instructorId,
        Guid courseId,
        string? search,
        CancellationToken cancellationToken = default);
}
