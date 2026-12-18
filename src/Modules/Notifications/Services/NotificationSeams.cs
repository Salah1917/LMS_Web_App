using Lms.Modules.Notifications.Domain;

namespace Lms.Modules.Notifications.Services;

/// <summary>
/// Sends a notification through a specific channel. Production implementations
/// can use MailKit/SMTP, SendGrid, or an email sending service. This seam keeps
/// the delivery mechanism out of the domain and application layers.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(
        Notification notification,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Queues notifications for background delivery. Production implementations can
/// use Hangfire, Azure Service Bus, RabbitMQ, or another durable queue.
/// </summary>
public interface INotificationQueue
{
    Task EnqueueAsync(
        Notification notification,
        TimeSpan? delay = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Logs delivery attempts for observability and retry decisions.
/// </summary>
public interface INotificationDeliveryLog
{
    Task RecordAttemptAsync(
        Guid notificationId,
        bool succeeded,
        string? errorMessage,
        int attemptNumber,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// In-memory email sender used in tests and development. Captures sent
/// notifications for verification without contacting an SMTP server.
/// </summary>
public sealed class InMemoryEmailSender : IEmailSender
{
    private readonly List<Notification> _sent = [];

    public IReadOnlyList<Notification> Sent => _sent;

    public Task SendAsync(
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        _sent.Add(notification);
        return Task.CompletedTask;
    }
}

/// <summary>
/// In-memory notification queue used in tests and development. Stores enqueued
/// notifications for verification without a durable queue.
/// </summary>
public sealed class InMemoryNotificationQueue : INotificationQueue
{
    private readonly List<(Notification Notification, TimeSpan? Delay)> _queued = [];

    public IReadOnlyList<(Notification Notification, TimeSpan? Delay)> Queued => _queued;

    public Task EnqueueAsync(
        Notification notification,
        TimeSpan? delay = null,
        CancellationToken cancellationToken = default)
    {
        _queued.Add((notification, delay));
        return Task.CompletedTask;
    }
}

/// <summary>
/// In-memory delivery log used in tests and development.
/// </summary>
public sealed class InMemoryNotificationDeliveryLog : INotificationDeliveryLog
{
    private readonly List<(Guid NotificationId, bool Succeeded, string? ErrorMessage, int AttemptNumber)> _attempts = [];

    public IReadOnlyList<(Guid NotificationId, bool Succeeded, string? ErrorMessage, int AttemptNumber)> Attempts =>
        _attempts;

    public Task RecordAttemptAsync(
        Guid notificationId,
        bool succeeded,
        string? errorMessage,
        int attemptNumber,
        CancellationToken cancellationToken = default)
    {
        _attempts.Add((notificationId, succeeded, errorMessage, attemptNumber));
        return Task.CompletedTask;
    }
}