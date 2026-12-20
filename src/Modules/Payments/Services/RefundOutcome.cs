namespace Lms.Modules.Payments.Services;

/// <summary>Outcome returned by the refund processor.</summary>
public sealed record RefundOutcome(
    bool Success,
    string? RefundId,
    string? ErrorCode,
    string? ErrorMessage);
