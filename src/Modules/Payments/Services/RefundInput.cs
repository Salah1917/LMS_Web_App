namespace Lms.Modules.Payments.Services;

/// <summary>Inputs for a refund sent through the payment abstraction.</summary>
public sealed record RefundInput(
    Guid PaymentId,
    decimal Amount,
    string? Reason);
