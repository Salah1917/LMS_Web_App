using Lms.Modules.Notifications.Domain;
using Lms.SharedKernel.Common;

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
/// Resolves a user's email address for email notifications. The Notifications
/// module never references the Users or Auth modules; this seam is implemented
/// by <c>Lms.Api</c> (or a test stub) and queried by handlers that need an
/// email address but only have a user id.
/// </summary>
public interface IUserEmailProvider
{
    Task<Result<string>> GetEmailAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// In-memory email provider used in tests and development. Returns a
/// deterministic email for each user id without referencing Users/Auth.
/// </summary>
public sealed class InMemoryUserEmailProvider : IUserEmailProvider
{
    private readonly Dictionary<Guid, string> _emails = [];

    public IReadOnlyDictionary<Guid, string> Emails => _emails;

    public void Set(Guid userId, string email) => _emails[userId] = email;

    public Task<Result<string>> GetEmailAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (_emails.TryGetValue(userId, out var email))
        {
            return Task.FromResult(Result<string>.Success(email));
        }

        return Task.FromResult(Result<string>.Failure(
            new Error("user_email_not_found", $"No email is known for user {userId}.", ErrorType.NotFound)));
    }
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