using System.Text.Json.Serialization;

namespace Lms.Modules.Payments.Contracts;

/// <summary>Request to create a checkout payment intent for a course.</summary>
public sealed record CheckoutRequest(
    [property: JsonPropertyName("course_id")] Guid CourseId,
    [property: JsonPropertyName("coupon_code")] string? CouponCode);

/// <summary>Response returned by the checkout endpoint.</summary>
public sealed record CheckoutResponse(
    [property: JsonPropertyName("payment_intent_id")] string? PaymentIntentId,
    [property: JsonPropertyName("client_secret")] string? ClientSecret,
    [property: JsonPropertyName("source")] string Source,
    [property: JsonPropertyName("amount")] decimal Amount,
    [property: JsonPropertyName("currency")] string Currency);
