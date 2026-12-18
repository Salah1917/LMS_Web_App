using System.Collections.Concurrent;

namespace Lms.Modules.Enrollment.Services;

/// <summary>Configurable admin role lookup used until Auth is wired into the guard.</summary>
public sealed class InMemoryUserRoleProvider : IUserRoleProvider
{
    private readonly ConcurrentDictionary<Guid, bool> _admins = new();

    public void SetAdmin(Guid userId, bool isAdmin) => _admins[userId] = isAdmin;

    public Task<bool> IsAdminAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_admins.TryGetValue(userId, out var isAdmin) && isAdmin);
}
