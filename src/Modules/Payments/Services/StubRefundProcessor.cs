using System.Collections.Concurrent;

namespace Lms.Modules.Payments.Services;

/// <summary>
/// Default refund processor used until Stripe is wired. Records outcomes for
/// assertion in tests and supports failure injection.
/// </summary>
public sealed class StubRefundProcessor : IRefundProcessor
{
    private readonly ConcurrentDictionary<Guid, RefundOutcome> _outcomes = new();

    public int CallCount { get; private set; }
    public bool FailNextRefund { get; set; }

    public Task<RefundOutcome> RefundAsync(
        RefundInput input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CallCount++;

        if (FailNextRefund)
        {
            FailNextRefund = false;
            var outcome = new RefundOutcome(
                false,
                null,
                "payment_refund_failed",
                "The payment provider rejected the refund.");
            _outcomes[input.PaymentId] = outcome;
            return Task.FromResult(outcome);
        }

        var refundId = $"rf_{Guid.NewGuid():N}";
        var outcomeSuccess = new RefundOutcome(true, refundId, null, null);
        _outcomes[input.PaymentId] = outcomeSuccess;
        return Task.FromResult(outcomeSuccess);
    }

    public RefundOutcome? GetOutcome(Guid paymentId) =>
        _outcomes.TryGetValue(paymentId, out var outcome) ? outcome : null;
}
