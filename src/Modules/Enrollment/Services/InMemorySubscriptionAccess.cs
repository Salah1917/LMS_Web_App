using System.Collections.Concurrent;

namespace Lms.Modules.Enrollment.Services;

/// <summary>Configurable subscription state used until Payments is wired.</summary>
public sealed class InMemorySubscriptionAccess : ISubscriptionAccess
{
    private readonly ConcurrentDictionary<Guid, bool> _active = new();

    public void SetActive(Guid userId, bool active) => _active[userId] = active;

    public Task<bool> HasActiveSubscriptionAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_active.TryGetValue(userId, out var active) && active);
}
