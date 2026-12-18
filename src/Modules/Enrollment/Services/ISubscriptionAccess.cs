namespace Lms.Modules.Enrollment.Services;

/// <summary>Clean seam for active-subscription checks owned by Payments later.</summary>
public interface ISubscriptionAccess
{
    Task<bool> HasActiveSubscriptionAsync(Guid userId, CancellationToken cancellationToken = default);
}
