namespace Lms.Modules.Payments.Services;

/// <summary>Outcome of creating a payment intent through the gateway.</summary>
public sealed record PaymentIntentResult(
    bool Success,
    string? PaymentIntentId,
    string? ClientSecret,
    string? ErrorCode,
    string? ErrorMessage);
