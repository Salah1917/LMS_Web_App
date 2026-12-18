using Lms.Modules.Notifications.Contracts;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Notifications;

/// <summary>
/// Public facade for the Notifications module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain/application/infrastructure types stay
/// private.
/// </summary>
public interface INotificationsApi
{
    /// <summary>Lists the current user's notifications, newest first.</summary>
    Task<Result<NotificationsListResponse>> GetNotificationsAsync(
        Guid userId,
        bool? unreadOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Marks a notification as read. Returns 404 if not found or not owned.</summary>
    Task<Result> MarkAsReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default);

    /// <summary>Marks all of the current user's notifications as read.</summary>
    Task<Result<int>> MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the current user's notification preferences.</summary>
    Task<Result<NotificationPreferenceResponse>> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>Updates the current user's notification preferences.</summary>
    Task<Result<NotificationPreferenceResponse>> UpdatePreferencesAsync(
        Guid userId,
        UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken = default);
}