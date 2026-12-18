using System.Collections.Concurrent;

namespace Lms.Modules.Payments.Services;

/// <summary>
/// Deterministic payment gateway stub used until Stripe is wired. Supports
/// failure injection so tests can exercise failure and refund paths.
/// </summary>
public sealed class StubPaymentGateway : IPaymentGateway
{
    private readonly ConcurrentDictionary<string, PaymentIntentResult> _intents = new();
    private readonly ConcurrentDictionary<string, SubscriptionResult> _subscriptions = new();

    public int CreatePaymentIntentCallCount { get; private set; }
    public int CreateSubscriptionCallCount { get; private set; }
    public int RefundCallCount { get; private set; }
    public int CancelSubscriptionCallCount { get; private set; }
    public bool FailNextPaymentIntent { get; set; }
    public bool FailNextRefund { get; set; }

    public Task<PaymentIntentResult> CreatePaymentIntentAsync(
        Guid paymentId,
        decimal amount,
        string currency,
        string? metadata,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CreatePaymentIntentCallCount++;

        if (FailNextPaymentIntent)
        {
            FailNextPaymentIntent = false;
            return Task.FromResult(new PaymentIntentResult(
                false,
                null,
                null,
                "payment_intent_failed",
                "The payment gateway rejected the payment intent."));
        }

        var intentId = $"pi_{Guid.NewGuid():N}";
        var secret = $"pi_{Guid.NewGuid():N}_secret";
        var result = new PaymentIntentResult(true, intentId, secret, null, null);
        _intents[intentId] = result;
        return Task.FromResult(result);
    }

    public Task<SubscriptionResult> CreateSubscriptionAsync(
        Guid subscriptionId,
        Guid planId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CreateSubscriptionCallCount++;

        var stripeId = $"sub_{Guid.NewGuid():N}";
        var result = new SubscriptionResult(true, stripeId, $"{stripeId}_secret", null, null);
        _subscriptions[stripeId] = result;
        return Task.FromResult(result);
    }

    public Task<bool> RefundAsync(
        Guid paymentId,
        decimal amount,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        RefundCallCount++;

        if (FailNextRefund)
        {
            FailNextRefund = false;
            return Task.FromResult(false);
        }

        return Task.FromResult(true);
    }

    public Task CancelSubscriptionAsync(
        string stripeSubscriptionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CancelSubscriptionCallCount++;
        return Task.CompletedTask;
    }
}
