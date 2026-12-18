using Lms.Modules.Notifications.Domain;

namespace Lms.Modules.Notifications.Data;

/// <summary>Persistence contract for notifications and preferences.</summary>
public interface INotificationRepository
{
    Task<Notification?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<NotificationPreference?> FindPreferenceByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Notification>> GetByUserAsync(
        Guid userId,
        bool? unreadOnly = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<int> CountByUserAsync(
        Guid userId,
        bool? unreadOnly = null,
        CancellationToken cancellationToken = default);

    Task<int> CountUnreadByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task AddAsync(Notification notification, CancellationToken cancellationToken = default);

    Task AddPreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}