using Lms.SharedKernel.Common;

namespace Lms.Modules.Analytics.Services;

/// <summary>
/// Seam for enriching student summaries with profile data (name, avatar).
/// Analytics never references the Users module; this is implemented by
/// <c>Lms.Api</c> (or a test stub) and queried when listing course students.
/// </summary>
public interface IStudentProfileProvider
{
    /// <summary>Returns the display name for a user, or null if unknown.</summary>
    Task<string?> GetNameAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Returns the avatar URL for a user, or null if unknown.</summary>
    Task<string?> GetAvatarUrlAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>In-memory student profile provider for tests and development.</summary>
public sealed class InMemoryStudentProfileProvider : IStudentProfileProvider
{
    private readonly Dictionary<Guid, (string? Name, string? AvatarUrl)> _profiles = [];

    public IReadOnlyDictionary<Guid, (string? Name, string? AvatarUrl)> Profiles => _profiles;

    public void Set(Guid userId, string? name, string? avatarUrl = null) =>
        _profiles[userId] = (name, avatarUrl);

    public Task<string?> GetNameAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        _profiles.TryGetValue(userId, out var profile);
        return Task.FromResult(profile.Name);
    }

    public Task<string?> GetAvatarUrlAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        _profiles.TryGetValue(userId, out var profile);
        return Task.FromResult(profile.AvatarUrl);
    }
}
