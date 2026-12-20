namespace Lms.Modules.Enrollment.Services;

/// <summary>
/// Default refund adapter used until Payments is wired. Returns a deterministic
/// refund id and supports failure injection for tests.
/// </summary>
public sealed class StubPaymentRefunder : IPaymentRefunder
{
    public int CallCount { get; private set; }
    public bool FailNextRefund { get; set; }

    public Task<RefundOutcome> RefundAsync(
        RefundRequestInput request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CallCount++;

        if (FailNextRefund)
        {
            FailNextRefund = false;
            return Task.FromResult(new RefundOutcome(
                false,
                null,
                "payment_refund_failed",
                "The payment provider rejected the refund."));
        }

        return Task.FromResult(new RefundOutcome(
            true,
            $"rf_{Guid.NewGuid():N}",
            null,
            null));
    }
}
