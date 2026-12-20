namespace Lms.Modules.Enrollment.Services;

/// <summary>Short-lived cache for per-(user, course) access decisions.</summary>
public interface IAccessCache
{
    Task<bool?> TryGetAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default);
    Task SetAsync(
        Guid userId,
        Guid courseId,
        bool allowed,
        TimeSpan ttl,
        CancellationToken cancellationToken = default);
    Task InvalidateAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default);
}
