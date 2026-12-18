using System.Text.Json.Serialization;

namespace Lms.Modules.Payments.Contracts;

/// <summary>Simplified webhook event envelope used for signature and idempotency checks.</summary>
public sealed record WebhookEventRequest(
    [property: JsonPropertyName("event_id")] string EventId,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("payment_intent_id")] string? PaymentIntentId,
    [property: JsonPropertyName("subscription_id")] string? SubscriptionId,
    [property: JsonPropertyName("payload")] string? Payload);

/// <summary>Outcome of processing a webhook event.</summary>
public sealed record WebhookResult(
    [property: JsonPropertyName("event_id")] string EventId,
    [property: JsonPropertyName("processed")] bool Processed,
    [property: JsonPropertyName("duplicate")] bool Duplicate);
