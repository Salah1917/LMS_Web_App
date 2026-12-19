using Lms.Modules.Auth.Domain;
using Lms.SharedKernel.Accounts;
using Lms.SharedKernel.Common;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Auth.Services;

/// <summary>
/// Adapts Auth account state to the shared account-management contract used by
/// other modules (notably Users) without exposing Auth types across boundaries.
/// </summary>
public sealed class AuthAccountManager(AuthManager auth, ILogger<AuthAccountManager> logger) : IUserAccountManager
{
    private readonly ILogger<AuthAccountManager> _logger = logger;

    public Task RevokeSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Revoking all sessions for user {UserId}", userId);
        return auth.LogoutAllAsync(userId, cancellationToken);
    }

    public Task<Result> SetStatusAsync(
        Guid userId,
        AccountStatus status,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Setting status {Status} for user {UserId}", status, userId);
        var userStatus = status switch
        {
            AccountStatus.Active => UserStatus.Active,
            AccountStatus.Suspended => UserStatus.Suspended,
            AccountStatus.Banned => UserStatus.Banned,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown account status.")
        };

        return auth.SetUserStatusAsync(userId, userStatus, reason, cancellationToken);
    }
}