namespace Lms.Modules.Analytics.Services;

/// <summary>
/// Seam for platform-level stats that Analytics cannot compute from its own
/// read models (for example total users and active students, which live in
/// the Users module). Implemented by <c>Lms.Api</c> over the Users public
/// seam.
/// </summary>
public interface IPlatformStatsProvider
{
    /// <summary>Total registered users.</summary>
    Task<int> GetTotalUsersAsync(CancellationToken cancellationToken = default);

    /// <summary>Users active in the last 30 days (relative to <paramref name="cutoff"/>).</summary>
    Task<int> GetActiveStudents30dAsync(
        DateTimeOffset cutoff,
        CancellationToken cancellationToken = default);
}

/// <summary>Default platform stats provider returning zeros; replaced by the host.</summary>
public sealed class DefaultPlatformStatsProvider : IPlatformStatsProvider
{
    public Task<int> GetTotalUsersAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> GetActiveStudents30dAsync(
        DateTimeOffset cutoff,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
