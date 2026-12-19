using System;
using Lms.Modules.Notifications.Contracts;
using Lms.Modules.Notifications.Data;
using Lms.Modules.Notifications.Domain;
using Lms.Modules.Notifications.Services;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Time;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Notifications.Services;

/// <summary>
/// Application facade for notifications. Manages in-app notification lists,
/// read/unread state, preferences, and coordinates event-driven email delivery
/// through sender/queue seams.
/// </summary>
public sealed class NotificationsManager(
    INotificationRepository repository,
    IEmailSender emailSender,
    INotificationQueue notificationQueue,
    INotificationDeliveryLog deliveryLog,
    IUserEmailProvider userEmailProvider,
    IClock clock,
    ILogger<NotificationsManager> logger) : INotificationsApi
{
    private readonly ILogger<NotificationsManager> _logger = logger;
    public async Task<Result<NotificationsListResponse>> GetNotificationsAsync(
        Guid userId,
        bool? unreadOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Fail<NotificationsListResponse>("user_id_required", "A user id is required.");
        }

        if (page < 1)
        {
            return Fail<NotificationsListResponse>("page_invalid", "Page must be at least one.");
        }

        if (pageSize < 1 || pageSize > 100)
        {
            return Fail<NotificationsListResponse>("page_size_invalid", "Page size must be between one and 100.");
        }

        var notifications = await repository.GetByUserAsync(
            userId,
            unreadOnly,
            page,
            pageSize,
            cancellationToken);

        var totalCount = await repository.CountByUserAsync(userId, unreadOnly, cancellationToken);
        var unreadCount = await repository.CountUnreadByUserAsync(userId, cancellationToken);

        _logger.LogInformation("Retrieved {Count} notifications for user {UserId} (unread: {UnreadCount})", notifications.Count, userId, unreadCount);

        return Success(new NotificationsListResponse(
            notifications.Select(Map).ToList(),
            page,
            pageSize,
            totalCount,
            unreadCount));
    }

    public async Task<Result> MarkAsReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Fail("user_id_required", "A user id is required.");
        }

        var notification = await repository.FindByIdAsync(notificationId, cancellationToken);
        if (notification is null)
        {
            return Fail("notification_not_found", "The notification was not found.", ErrorType.NotFound);
        }

        if (notification.UserId != userId)
        {
            return Fail("not_notification_owner", "You do not own this notification.", ErrorType.Forbidden);
        }

        var result = notification.MarkAsRead(clock);
        if (!result.IsSuccess)
        {
            return Fail(result.Error!);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<int>> MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Fail<int>("user_id_required", "A user id is required.");
        }

        var notifications = await repository.GetUnreadTrackedByUserAsync(userId, cancellationToken);

        var unread = notifications.ToList();
        foreach (var notification in unread)
        {
            notification.MarkAsRead(clock);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Success(unread.Count);
    }

    public async Task<Result<NotificationPreferenceResponse>> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Fail<NotificationPreferenceResponse>("user_id_required", "A user id is required.");
        }

        var preference = await repository.FindPreferenceByUserIdAsync(userId, cancellationToken);
        if (preference is null)
        {
            return Fail<NotificationPreferenceResponse>(
                "preferences_not_found",
                "Notification preferences were not found for this user.",
                ErrorType.NotFound);
        }

        return Success(MapPreference(preference));
    }

    public async Task<Result<NotificationPreferenceResponse>> UpdatePreferencesAsync(
        Guid userId,
        UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Fail<NotificationPreferenceResponse>("user_id_required", "A user id is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Language))
        {
            return Fail<NotificationPreferenceResponse>("language_required", "A language is required.", ErrorType.Validation);
        }

        if (request.Language.Length > NotificationPreference.MaxLanguageLength)
        {
            return Fail<NotificationPreferenceResponse>(
                "language_too_long",
                $"Language cannot exceed {NotificationPreference.MaxLanguageLength} characters.",
                ErrorType.Validation);
        }

        var preference = await repository.FindPreferenceByUserIdAsync(userId, cancellationToken);
        if (preference is null)
        {
            var created = NotificationPreference.Create(
                userId,
                request.EmailEnabled,
                request.PromotionalEmailsEnabled,
                request.Language,
                clock);
            if (!created.IsSuccess)
            {
                return Fail<NotificationPreferenceResponse>(created.Error!);
            }

            await repository.AddPreferenceAsync(created.Value, cancellationToken);
            return Success(MapPreference(created.Value));
        }

        var result = preference.Update(
            request.EmailEnabled,
            request.PromotionalEmailsEnabled,
            request.Language,
            clock);
        if (!result.IsSuccess)
        {
            return Fail<NotificationPreferenceResponse>(result.Error!);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Success(MapPreference(preference));
    }

    /// <summary>
    /// Creates an in-app notification for a user. Used by event handlers.
    /// </summary>
    public async Task<Result<Notification>> CreateInAppNotificationAsync(
        Guid userId,
        NotificationType type,
        string subject,
        string body,
        string? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var notification = Notification.Create(
            userId,
            NotificationChannel.InApp,
            type,
            string.Empty,
            subject,
            body,
            "in_app",
            metadata,
            clock);

        if (!notification.IsSuccess)
        {
            return notification;
        }

        await repository.AddAsync(notification.Value, cancellationToken);
        return notification;
    }

    /// <summary>
    /// Creates and sends an email notification for a user. Respects promotional
    /// email opt-out preferences; transactional emails are always delivered.
    /// </summary>
    public async Task<Result<Notification>> CreateAndSendEmailAsync(
        Guid userId,
        string recipientEmail,
        NotificationType type,
        string subject,
        string body,
        string templateName,
        string? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var preference = await repository.FindPreferenceByUserIdAsync(userId, cancellationToken);
        if (preference is not null && !preference.EmailEnabled)
        {
            return Result<Notification>.Failure(
                new Error("email_disabled", "Email notifications are disabled for this user.", ErrorType.Forbidden));
        }

        if (preference is not null && !preference.CanReceive(type))
        {
            return Result<Notification>.Failure(
                new Error("promotional_opted_out", "The user has opted out of promotional emails.", ErrorType.Forbidden));
        }

        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            var emailResult = await userEmailProvider.GetEmailAsync(userId, cancellationToken);
            if (!emailResult.IsSuccess)
            {
                return Result<Notification>.Failure(
                    new Error("user_email_not_found", emailResult.Error!.Description, ErrorType.NotFound));
            }
            recipientEmail = emailResult.Value!;
        }

        var notification = Notification.Create(
            userId,
            NotificationChannel.Email,
            type,
            recipientEmail,
            subject,
            body,
            templateName,
            metadata,
            clock);

        if (!notification.IsSuccess)
        {
            return notification;
        }

        await repository.AddAsync(notification.Value, cancellationToken);

        try
        {
            await emailSender.SendAsync(notification.Value, cancellationToken);
            var markResult = notification.Value.MarkSent(clock);
            if (!markResult.IsSuccess)
            {
                return Result<Notification>.Failure(markResult.Error!);
            }
            await repository.SaveChangesAsync(cancellationToken);

            await deliveryLog.RecordAttemptAsync(
                notification.Value.Id,
                true,
                null,
                1,
                cancellationToken);

            return notification;
        }
        catch (Exception ex)
        {
            var backoff = TimeSpan.FromMinutes(5);
            var markResult = notification.Value.MarkFailed(1, backoff, clock);
            if (!markResult.IsSuccess)
            {
                return Result<Notification>.Failure(markResult.Error!);
            }
            await repository.SaveChangesAsync(cancellationToken);

            await deliveryLog.RecordAttemptAsync(
                notification.Value.Id,
                false,
                ex.Message,
                1,
                cancellationToken);

            await notificationQueue.EnqueueAsync(notification.Value, backoff, cancellationToken);

            return Result<Notification>.Failure(
                new Error("email_send_failed", "Failed to send email notification.", ErrorType.Failure));
        }
    }

    private static NotificationResponse Map(Notification notification) =>
        new(
            notification.Id,
            notification.UserId,
            notification.Channel.ToString(),
            notification.Type.ToString(),
            notification.RecipientEmail,
            notification.Subject,
            notification.Status.ToString(),
            notification.ReadAt.HasValue,
            notification.CreatedAt,
            notification.SentAt,
            notification.RetryCount);

    private static NotificationPreferenceResponse MapPreference(NotificationPreference preference) =>
        new(
            preference.Id,
            preference.UserId,
            preference.EmailEnabled,
            preference.PromotionalEmailsEnabled,
            preference.Language,
            preference.CreatedAt,
            preference.UpdatedAt);

    private static Result<T> Fail<T>(Error error) => Result<T>.Failure(error);

    private static Result<T> Fail<T>(string code, string description, ErrorType type = ErrorType.Failure) =>
        Result<T>.Failure(new Error(code, description, type));

    private static Result<T> Success<T>(T value) => Result<T>.Success(value);

    private static Result Fail(Error error) => Result.Failure(error);

    private static Result Fail(string code, string description, ErrorType type = ErrorType.Failure) =>
        Result.Failure(new Error(code, description, type));

    private static Result Success() => Result.Success();
}