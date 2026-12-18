using System.Collections.Concurrent;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Enrollment.Services;

/// <summary>Clock-aware in-memory cache; a Redis adapter can replace this seam.</summary>
public sealed class InMemoryAccessCache(IClock clock) : IAccessCache
{
    private readonly ConcurrentDictionary<(Guid UserId, Guid CourseId), (bool Allowed, DateTimeOffset ExpiresAt)> _entries = new();

    public Task<bool?> TryGetAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default)
    {
        var key = (userId, courseId);
        if (!_entries.TryGetValue(key, out var entry))
        {
            return Task.FromResult<bool?>(null);
        }

        if (entry.ExpiresAt <= clock.UtcNow)
        {
            _entries.TryRemove(key, out _);
            return Task.FromResult<bool?>(null);
        }

        return Task.FromResult<bool?>(entry.Allowed);
    }

    public Task SetAsync(
        Guid userId,
        Guid courseId,
        bool allowed,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        _entries[(userId, courseId)] = (allowed, clock.UtcNow.Add(ttl));
        return Task.CompletedTask;
    }

    public Task InvalidateAsync(Guid userId, Guid courseId, CancellationToken cancellationToken = default)
    {
        _entries.TryRemove((userId, courseId), out _);
        return Task.CompletedTask;
    }
}
