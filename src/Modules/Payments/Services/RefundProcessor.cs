using Lms.Modules.Payments.Data;
using Lms.Modules.Payments.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Payments.Services;

/// <summary>
/// Processes refund requests originating from other modules (e.g. Enrollment
/// via the host adapter) without those modules referencing Payments directly.
/// </summary>
public sealed class RefundProcessor(
    IPaymentRepository repository,
    IPaymentGateway gateway,
    IClock clock) : IRefundProcessor
{
    public async Task<RefundOutcome> RefundAsync(
        RefundInput input,
        CancellationToken cancellationToken = default)
    {
        var payment = await repository.FindByIdAsync(input.PaymentId, cancellationToken);
        if (payment is null)
        {
            return new RefundOutcome(false, null, "payment_not_found", "The payment was not found.");
        }
        if (!payment.IsSucceeded)
        {
            return new RefundOutcome(false, null, "payment_not_succeeded", "Only a succeeded payment can be refunded.");
        }
        if (input.Amount <= 0m)
        {
            return new RefundOutcome(false, null, "amount_invalid", "The refund amount must be greater than zero.");
        }
        if (input.Amount > payment.Amount)
        {
            return new RefundOutcome(false, null, "amount_exceeds_payment", "The refund amount exceeds the payment amount.");
        }

        var gatewaySucceeded = await gateway.RefundAsync(payment.Id, input.Amount, input.Reason, cancellationToken);
        if (!gatewaySucceeded)
        {
            var failed = Refund.Create(
                input.PaymentId,
                input.Amount,
                input.Reason,
                providerRefundId: null,
                status: RefundStatus.Failed,
                clock: clock);
            if (!failed.IsSuccess)
            {
                return new RefundOutcome(false, null, failed.Error!.Code, failed.Error.Description);
            }
            await repository.AddAsync(failed.Value, cancellationToken);
            return new RefundOutcome(false, null, "payment_refund_failed", "The payment provider rejected the refund.");
        }

        var marked = payment.MarkRefunded();
        if (!marked.IsSuccess)
        {
            return new RefundOutcome(false, null, marked.Error!.Code, marked.Error.Description);
        }

        var providerRefundId = $"rf_{Guid.NewGuid():N}";
        var succeeded = Refund.Create(
            input.PaymentId,
            input.Amount,
            input.Reason,
            providerRefundId: providerRefundId,
            status: RefundStatus.Succeeded,
            clock: clock);
        if (!succeeded.IsSuccess)
        {
            return new RefundOutcome(false, null, succeeded.Error!.Code, succeeded.Error.Description);
        }
        await repository.AddAsync(succeeded.Value, cancellationToken);

        return new RefundOutcome(true, succeeded.Value.Id.ToString(), null, null);
    }
}
