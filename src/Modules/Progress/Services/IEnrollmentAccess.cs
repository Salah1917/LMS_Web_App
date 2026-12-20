namespace Lms.Modules.Progress.Services;

/// <summary>
/// Clean seam over enrollment/access. Progress must not reference Enrollment, so
/// the host adapter delegates to <c>IEnrollmentApi.CanAccess</c>; the default
/// stub denies access until wired.
/// </summary>
public interface IEnrollmentAccess
{
    Task<bool> CanAccessCourseAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default);
}

/// <summary>Default access guard: denies everything until the host adapter is wired.</summary>
public sealed class StubEnrollmentAccess : IEnrollmentAccess
{
    private readonly HashSet<(Guid UserId, Guid CourseId)> _allowed = new();

    public void SetAllowed(Guid userId, Guid courseId, bool allowed = true)
    {
        if (allowed)
        {
            _allowed.Add((userId, courseId));
        }
        else
        {
            _allowed.Remove((userId, courseId));
        }
    }

    public Task<bool> CanAccessCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_allowed.Contains((userId, courseId)));
}