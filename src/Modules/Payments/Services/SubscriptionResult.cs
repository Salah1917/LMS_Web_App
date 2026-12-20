namespace Lms.Modules.Payments.Services;

/// <summary>Outcome of creating a subscription through the gateway.</summary>
public sealed record SubscriptionResult(
    bool Success,
    string? StripeSubscriptionId,
    string? ClientSecret,
    string? ErrorCode,
    string? ErrorMessage);
