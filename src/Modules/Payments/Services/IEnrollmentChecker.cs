namespace Lms.Modules.Payments.Services;

/// <summary>
/// Clean seam for enrollment checks used by checkout. Payments must not
/// reference Enrollment, so the host adapter provides the real implementation.
/// </summary>
public interface IEnrollmentChecker
{
    Task<bool> IsEnrolledAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default);
}

/// <summary>Default enrollment checker: assumes no enrollment until wired.</summary>
public sealed class StubEnrollmentChecker : IEnrollmentChecker
{
    private readonly HashSet<(Guid UserId, Guid CourseId)> _enrolled = new();

    public void SetEnrolled(Guid userId, Guid courseId, bool enrolled = true)
    {
        if (enrolled)
        {
            _enrolled.Add((userId, courseId));
        }
        else
        {
            _enrolled.Remove((userId, courseId));
        }
    }

    public Task<bool> IsEnrolledAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_enrolled.Contains((userId, courseId)));
}
