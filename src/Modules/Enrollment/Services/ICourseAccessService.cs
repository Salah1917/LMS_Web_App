namespace Lms.Modules.Enrollment.Services;

/// <summary>
/// Public access guard used by course content, streaming, quizzes and progress.
/// Implemented by <c>EnrollmentManager</c> and exposed through <c>IEnrollmentApi</c>.
/// </summary>
public interface ICourseAccessService
{
    Task<bool> CanAccess(Guid userId, Guid courseId, CancellationToken cancellationToken = default);
    Task InvalidateAccess(Guid userId, Guid courseId, CancellationToken cancellationToken = default);
}
