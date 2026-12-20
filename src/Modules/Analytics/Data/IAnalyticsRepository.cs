using Lms.Modules.Analytics.Domain;

namespace Lms.Modules.Analytics.Data;

/// <summary>
/// Persistence contract for analytics read models. Implementations project
/// MediatR events into the <c>analytics</c> schema idempotently.
/// </summary>
public interface IAnalyticsRepository
{
    /// <summary>Returns true if an enrollment has already been projected.</summary>
    Task<bool> EnrollmentProjectedAsync(Guid enrollmentId, CancellationToken cancellationToken = default);

    /// <summary>Adds a daily enrollment read model.</summary>
    Task AddDailyEnrollmentAsync(
        Guid id,
        string dateKey,
        Guid courseId,
        int enrollmentCount,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default);

    /// <summary>Returns true if a student enrollment has already been projected.</summary>
    Task<bool> StudentEnrollmentProjectedAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default);

    /// <summary>Adds a student-course enrollment read model.</summary>
    Task AddStudentEnrollmentAsync(
        Guid id,
        Guid userId,
        Guid courseId,
        DateTimeOffset enrolledAt,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Upserts course metrics, optionally recording an enrollment, completion,
    /// revenue, or refund.
    /// </summary>
    Task UpsertCourseMetricsAsync(
        Guid courseId,
        Guid instructorId,
        string currency,
        bool recordEnrollment,
        bool recordCompletion,
        decimal? revenue,
        decimal? refund,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default);

    /// <summary>Upserts lesson metrics for a course/lesson.</summary>
    Task UpsertLessonMetricsAsync(
        Guid courseId,
        Guid lessonId,
        bool recordStart,
        bool recordCompletion,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default);

    /// <summary>Saves all pending changes.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    // Query methods used by the manager/API.

    Task<DailyEnrollment?> GetDailyEnrollmentAsync(
        string dateKey,
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DailyEnrollment>> GetDailyEnrollmentsAsync(
        Guid? courseId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default);

    Task<CourseMetrics?> GetCourseMetricsAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseMetrics>> GetCourseMetricsByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LessonMetrics>> GetLessonMetricsByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RatingDistribution>> GetRatingDistributionsByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetStudentIdsByCourseAsync(
        Guid courseId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountStudentsByCourseAsync(
        Guid courseId,
        string? search,
        CancellationToken cancellationToken = default);

    Task<int> CountTotalEnrollmentsByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default);

    Task<int> CountTotalCompletionsByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default);

    Task<decimal> GetTotalRevenueByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default);

    Task<int> CountPublishedCoursesByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default);

    Task<double> GetAverageRatingByInstructorAsync(
        Guid instructorId,
        CancellationToken cancellationToken = default);

    // Platform-level queries

    Task<int> CountTotalUsersAsync(CancellationToken cancellationToken = default);

    Task<int> CountActiveStudents30dAsync(DateTimeOffset cutoff, CancellationToken cancellationToken = default);

    Task<int> CountPublishedCoursesAsync(CancellationToken cancellationToken = default);

    Task<decimal> GetTotalRevenueAsync(CancellationToken cancellationToken = default);

    Task<decimal> GetTotalPlatformFeesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseMetrics>> GetTopCoursesByEnrollmentsAsync(
        int take,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseMetrics>> GetTopCoursesByRevenueAsync(
        int take,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseMetrics>> GetTopCoursesByStudentsAsync(
        int take,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseMetrics>> GetAllCourseMetricsAsync(
        CancellationToken cancellationToken = default);
}
