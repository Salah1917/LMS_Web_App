using Lms.Modules.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace Lms.Modules.Notifications.Data;

/// <summary>EF Core implementation of <see cref="INotificationRepository"/>.</summary>
public sealed class NotificationRepository(NotificationDbContext db) : INotificationRepository
{
    public Task<Notification?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Notifications.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    public Task<NotificationPreference?> FindPreferenceByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        db.NotificationPreferences.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Notification>> GetByUserAsync(
        Guid userId,
        bool? unreadOnly = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (unreadOnly.HasValue)
        {
            query = unreadOnly.Value
                ? query.Where(n => n.Status != NotificationStatus.Sent)
                : query.Where(n => n.Status == NotificationStatus.Sent);
        }

        return await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByUserAsync(
        Guid userId,
        bool? unreadOnly = null,
        CancellationToken cancellationToken = default)
    {
        var query = db.Notifications.AsNoTracking().Where(n => n.UserId == userId);

        if (unreadOnly.HasValue)
        {
            query = unreadOnly.Value
                ? query.Where(n => n.Status != NotificationStatus.Sent)
                : query.Where(n => n.Status == NotificationStatus.Sent);
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task<int> CountUnreadByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await db.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && n.Status != NotificationStatus.Sent, cancellationToken);
    }

    public async Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        await db.Notifications.AddAsync(notification, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddPreferenceAsync(
        NotificationPreference preference,
        CancellationToken cancellationToken = default)
    {
        await db.NotificationPreferences.AddAsync(preference, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}