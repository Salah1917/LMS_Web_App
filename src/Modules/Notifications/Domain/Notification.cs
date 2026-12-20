using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Notifications.Domain;

/// <summary>
/// Delivery channel for a notification.
/// </summary>
public enum NotificationChannel
{
    Email,
    InApp
}

/// <summary>
/// Delivery status of a notification.
/// </summary>
public enum NotificationStatus
{
    Pending,
    Sent,
    Failed,
    Suppressed
}

/// <summary>
/// Type of notification, used to determine whether it is transactional
/// (always delivered) or promotional (can be opted out).
/// </summary>
public enum NotificationType
{
    Welcome,
    InstructorApproved,
    CourseEnrolled,
    CoursePublished,
    PaymentSucceeded,
    PaymentFailed,
    SubscriptionPastDue,
    QuizSubmitted,
    CertificateIssued,
    VideoProcessed,
    VideoProcessingFailed,
    LessonCompleted,
    CourseCompleted,
    InactivityReminder
}

/// <summary>
/// A notification delivery record. Immutable after creation; status transitions
/// are tracked through <see cref="MarkSent"/>, <see cref="MarkFailed"/>, and
/// <see cref="MarkSuppressed"/>.
/// </summary>
public sealed class Notification : Entity<Guid>
{
    public const int MaxSubjectLength = 200;
    public const int MaxTemplateNameLength = 100;
    public const int MaxRecipientEmailLength = 320;
    public const int MaxMetadataLength = 1000;

    private Notification() : base(Guid.Empty) { }

    private Notification(
        Guid id,
        Guid userId,
        NotificationChannel channel,
        NotificationType type,
        string recipientEmail,
        string subject,
        string body,
        string templateName,
        string? metadata,
        DateTimeOffset createdAt,
        IClock clock)
        : base(id)
    {
        UserId = userId;
        Channel = channel;
        Type = type;
        RecipientEmail = recipientEmail;
        Subject = subject;
        Body = body;
        TemplateName = templateName;
        Metadata = metadata;
        Status = NotificationStatus.Pending;
        CreatedAt = createdAt;
        UpdatedAt = clock.UtcNow;
        SentAt = null;
        RetryCount = 0;
        NextRetryAt = null;
    }

    public Guid UserId { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public NotificationType Type { get; private set; }
    public string RecipientEmail { get; private set; } = string.Empty;
    public string Subject { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public string TemplateName { get; private set; } = string.Empty;
    public string? Metadata { get; private set; }
    public NotificationStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }
    public int RetryCount { get; private set; }
    public DateTimeOffset? NextRetryAt { get; private set; }

    public static Result<Notification> Create(
        Guid userId,
        NotificationChannel channel,
        NotificationType type,
        string recipientEmail,
        string subject,
        string body,
        string templateName,
        string? metadata,
        IClock clock)
    {
        Result<Notification> Fail(string code, string description) =>
            Result<Notification>.Failure(new Error(code, description, ErrorType.Validation));

        if (userId == Guid.Empty)
        {
            return Fail("user_id_required", "A user id is required.");
        }
        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            return Fail("recipient_email_required", "A recipient email is required.");
        }
        if (recipientEmail.Length > MaxRecipientEmailLength)
        {
            return Fail("recipient_email_too_long", $"Recipient email cannot exceed {MaxRecipientEmailLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(subject))
        {
            return Fail("subject_required", "A subject is required.");
        }
        if (subject.Length > MaxSubjectLength)
        {
            return Fail("subject_too_long", $"Subject cannot exceed {MaxSubjectLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(body))
        {
            return Fail("body_required", "A body is required.");
        }
        if (string.IsNullOrWhiteSpace(templateName))
        {
            return Fail("template_name_required", "A template name is required.");
        }
        if (templateName.Length > MaxTemplateNameLength)
        {
            return Fail("template_name_too_long", $"Template name cannot exceed {MaxTemplateNameLength} characters.");
        }
        if (metadata?.Length > MaxMetadataLength)
        {
            return Fail("metadata_too_long", $"Metadata cannot exceed {MaxMetadataLength} characters.");
        }

        var now = clock.UtcNow;
        return Result<Notification>.Success(new Notification(
            Guid.NewGuid(),
            userId,
            channel,
            type,
            recipientEmail.Trim(),
            subject.Trim(),
            body,
            templateName.Trim(),
            metadata,
            now,
            clock));
    }

    public Result MarkSent(IClock? clock = null)
    {
        if (Status == NotificationStatus.Sent)
        {
            return Result.Success();
        }

        Status = NotificationStatus.Sent;
        SentAt = (clock ?? new SystemClock()).UtcNow;
        UpdatedAt = SentAt.Value;
        RetryCount = 0;
        NextRetryAt = null;
        return Result.Success();
    }

    public Result MarkFailed(int retryCount, TimeSpan? backoff, IClock? clock = null)
    {
        Status = NotificationStatus.Failed;
        RetryCount = retryCount;
        UpdatedAt = (clock ?? new SystemClock()).UtcNow;
        NextRetryAt = backoff is { } b && b > TimeSpan.Zero
            ? UpdatedAt.Add(b)
            : null;
        return Result.Success();
    }

    public Result MarkSuppressed(IClock? clock = null)
    {
        Status = NotificationStatus.Suppressed;
        UpdatedAt = (clock ?? new SystemClock()).UtcNow;
        return Result.Success();
    }

    public Result MarkAsRead(IClock? clock = null)
    {
        if (ReadAt.HasValue)
        {
            return Result.Success();
        }

        ReadAt = (clock ?? new SystemClock()).UtcNow;
        UpdatedAt = ReadAt.Value;
        return Result.Success();
    }

    public bool IsTransactional =>
        Type is NotificationType.Welcome
            or NotificationType.PaymentSucceeded
            or NotificationType.PaymentFailed
            or NotificationType.CertificateIssued;
}

/// <summary>
/// User notification preferences. Controls whether promotional (non-transactional)
/// emails are enabled for a user. Transactional emails are always delivered.
/// </summary>
public sealed class NotificationPreference : Entity<Guid>
{
    public const int MaxLanguageLength = 10;

    private NotificationPreference() : base(Guid.Empty) { }

    private NotificationPreference(
        Guid id,
        Guid userId,
        bool emailEnabled,
        bool promotionalEmailsEnabled,
        string language,
        DateTimeOffset now)
        : base(id)
    {
        UserId = userId;
        EmailEnabled = emailEnabled;
        PromotionalEmailsEnabled = promotionalEmailsEnabled;
        Language = language;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid UserId { get; private set; }
    public bool EmailEnabled { get; private set; }
    public bool PromotionalEmailsEnabled { get; private set; }
    public string Language { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<NotificationPreference> Create(
        Guid userId,
        bool emailEnabled,
        bool promotionalEmailsEnabled,
        string language,
        IClock clock)
    {
        Result<NotificationPreference> Fail(string code, string description) =>
            Result<NotificationPreference>.Failure(new Error(code, description, ErrorType.Validation));

        if (userId == Guid.Empty)
        {
            return Fail("user_id_required", "A user id is required.");
        }
        if (string.IsNullOrWhiteSpace(language))
        {
            return Fail("language_required", "A language is required.");
        }
        if (language.Length > MaxLanguageLength)
        {
            return Fail("language_too_long", $"Language cannot exceed {MaxLanguageLength} characters.");
        }

        return Result<NotificationPreference>.Success(new NotificationPreference(
            Guid.NewGuid(),
            userId,
            emailEnabled,
            promotionalEmailsEnabled,
            language.Trim(),
            clock.UtcNow));
    }

    public Result Update(
        bool? emailEnabled = null,
        bool? promotionalEmailsEnabled = null,
        string? language = null,
        IClock? clock = null)
    {
        if (emailEnabled.HasValue)
        {
            EmailEnabled = emailEnabled.Value;
        }

        if (promotionalEmailsEnabled.HasValue)
        {
            PromotionalEmailsEnabled = promotionalEmailsEnabled.Value;
        }

        if (language is { Length: > 0 })
        {
            if (language.Length > MaxLanguageLength)
            {
                return Result.Failure(new Error("language_too_long", $"Language cannot exceed {MaxLanguageLength} characters.", ErrorType.Validation));
            }

            Language = language.Trim();
        }

        UpdatedAt = (clock ?? new SystemClock()).UtcNow;
        return Result.Success();
    }

    public bool CanReceive(NotificationType type)
    {
        // Transactional notifications are always delivered regardless of preferences.
        return type is NotificationType.Welcome
            or NotificationType.PaymentSucceeded
            or NotificationType.PaymentFailed
            or NotificationType.CertificateIssued
            || PromotionalEmailsEnabled;
    }
}
