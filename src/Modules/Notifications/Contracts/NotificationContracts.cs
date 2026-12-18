using System.Text.Json.Serialization;

namespace Lms.Modules.Notifications.Contracts;

/// <summary>Notification representation returned to its owner.</summary>
public sealed record NotificationResponse(
    Guid Id,
    [property: JsonPropertyName("user_id")] Guid UserId,
    [property: JsonPropertyName("channel")] string Channel,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("recipient_email")] string RecipientEmail,
    [property: JsonPropertyName("subject")] string Subject,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("is_read")] bool IsRead,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("sent_at")] DateTimeOffset? SentAt,
    [property: JsonPropertyName("retry_count")] int RetryCount);

/// <summary>Request to update notification preferences.</summary>
public sealed record UpdateNotificationPreferencesRequest(
    [property: JsonPropertyName("email_enabled")] bool EmailEnabled,
    [property: JsonPropertyName("promotional_emails_enabled")] bool PromotionalEmailsEnabled,
    [property: JsonPropertyName("language")] string Language);

/// <summary>Notification preference representation returned to its owner.</summary>
public sealed record NotificationPreferenceResponse(
    Guid Id,
    [property: JsonPropertyName("user_id")] Guid UserId,
    [property: JsonPropertyName("email_enabled")] bool EmailEnabled,
    [property: JsonPropertyName("promotional_emails_enabled")] bool PromotionalEmailsEnabled,
    [property: JsonPropertyName("language")] string Language,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updated_at")] DateTimeOffset UpdatedAt);

/// <summary>Paginated notification list response.</summary>
public sealed record NotificationsListResponse(
    IReadOnlyList<NotificationResponse> Data,
    int Page,
    int PageSize,
    int TotalCount,
    int UnreadCount);
