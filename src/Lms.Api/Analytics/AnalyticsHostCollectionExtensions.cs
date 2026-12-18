using Lms.Modules.Analytics.Services;
using Lms.Modules.Users;
using Lms.SharedKernel.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Api.Analytics;

/// <summary>
/// Resolves student names and avatars through the Users module's public API.
/// Analytics itself never references the Users module; this adapter lives in
/// the composition root.
/// </summary>
internal sealed class HostStudentProfileProvider(IUsersApi users) : IStudentProfileProvider
{
    public async Task<string?> GetNameAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var result = await users.GetUserProfileAsync(userId, cancellationToken);
        return result.IsSuccess ? result.Value.FullName : null;
    }

    public async Task<string?> GetAvatarUrlAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var result = await users.GetUserProfileAsync(userId, cancellationToken);
        return result.IsSuccess ? result.Value.AvatarUrl : null;
    }
}

/// <summary>
/// Sources platform-level user stats from the Users module's public API.
/// </summary>
internal sealed class HostPlatformStatsProvider(IUsersApi users) : IPlatformStatsProvider
{
    public async Task<int> GetTotalUsersAsync(CancellationToken cancellationToken = default)
    {
        var result = await users.GetAdminUsersAsync(
            role: null,
            status: null,
            search: null,
            page: 1,
            pageSize: 1,
            cancellationToken);
        return result.IsSuccess ? result.Value.TotalCount : 0;
    }

    public Task<int> GetActiveStudents30dAsync(
        DateTimeOffset cutoff,
        CancellationToken cancellationToken = default) =>
        // The Users public seam does not expose last-activity timestamps.
        // Return 0; a future implementation can wire this through an activity
        // seam or the Progress module's read models.
        Task.FromResult(0);
}

/// <summary>
/// Replaces Analytics's in-memory seams with the real cross-module adapters.
/// Call once from the host after registering all modules.
/// </summary>
public static class AnalyticsHostCollectionExtensions
{
    public static IServiceCollection AddAnalyticsIntegration(
        this IServiceCollection services)
    {
        services.RemoveAll<IStudentProfileProvider>();
        services.AddScoped<IStudentProfileProvider, HostStudentProfileProvider>();

        services.RemoveAll<IPlatformStatsProvider>();
        services.AddScoped<IPlatformStatsProvider, HostPlatformStatsProvider>();

        return services;
    }
}
