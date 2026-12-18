using System.Text.Json.Serialization;

namespace Lms.Modules.Payments.Contracts;

/// <summary>Request to create a subscription.</summary>
public sealed record SubscriptionRequest(
    [property: JsonPropertyName("plan_id")] Guid PlanId);

/// <summary>Response returned when subscribing.</summary>
public sealed record SubscriptionResponse(
    [property: JsonPropertyName("client_secret")] string? ClientSecret,
    [property: JsonPropertyName("status")] string Status);

/// <summary>One subscription plan returned to clients.</summary>
public sealed record PlanResponse(
    [property: JsonPropertyName("plan_id")] Guid PlanId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("interval")] string Interval,
    [property: JsonPropertyName("price")] decimal Price,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("features")] IReadOnlyList<string> Features);

/// <summary>Current subscription for the authenticated user.</summary>
public sealed record CurrentSubscriptionResponse(
    [property: JsonPropertyName("subscription_id")] Guid SubscriptionId,
    [property: JsonPropertyName("plan_id")] Guid PlanId,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("current_period_end")] DateTimeOffset CurrentPeriodEnd,
    [property: JsonPropertyName("cancel_at_period_end")] bool CancelAtPeriodEnd);
