using Lms.SharedKernel.Common;

namespace Lms.SharedKernel.Accounts;

/// <summary>
/// Shared contract for account-level actions that span Auth and Users. The
/// Users module depends on this abstraction instead of referencing Auth, and
/// Auth implements it against its own store.
/// </summary>
public interface IUserAccountManager
{
    Task RevokeSessionsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result> SetStatusAsync(
        Guid userId,
        AccountStatus status,
        string? reason,
        CancellationToken cancellationToken = default);
}