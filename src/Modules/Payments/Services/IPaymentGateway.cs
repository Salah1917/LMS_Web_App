namespace Lms.Modules.Payments.Services;

/// <summary>
/// Clean seam over the payment gateway (Stripe). Payments never calls Stripe
/// directly; a real adapter can be swapped in without touching the domain.
/// </summary>
public interface IPaymentGateway
{
    Task<PaymentIntentResult> CreatePaymentIntentAsync(
        Guid paymentId,
        decimal amount,
        string currency,
        string? metadata,
        CancellationToken cancellationToken = default);

    Task<SubscriptionResult> CreateSubscriptionAsync(
        Guid subscriptionId,
        Guid planId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default);

    Task<bool> RefundAsync(
        Guid paymentId,
        decimal amount,
        string? reason,
        CancellationToken cancellationToken = default);

    Task CancelSubscriptionAsync(
        string stripeSubscriptionId,
        CancellationToken cancellationToken = default);
}
