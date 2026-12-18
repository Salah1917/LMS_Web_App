using Lms.Modules.Payments.Data;
using Lms.Modules.Payments.Domain;
using Lms.Modules.Payments.Services;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;
using Microsoft.Extensions.Options;

namespace Lms.Modules.Payments.Handlers;

/// <summary>
/// Appends an instructor ledger reversal row when a refund is confirmed. Safe
/// to replay: a reversal already recorded for the payment is skipped.
/// </summary>
public sealed class PaymentRefundedHandler(
    IPaymentRepository repository,
    ICourseCatalog courses,
    IClock clock,
    IOptions<PaymentsOptions> options) : INotificationHandler<PaymentRefunded>
{
    public async Task Handle(PaymentRefunded notification, CancellationToken cancellationToken)
    {
        var payment = await repository.FindByIdAsync(notification.PaymentId, cancellationToken);
        if (payment is null || payment.Status != PaymentStatus.Refunded)
        {
            return;
        }

        var course = await courses.GetAsync(payment.CourseId ?? Guid.Empty, cancellationToken);
        var instructorId = course?.InstructorId;
        if (instructorId == null || instructorId == Guid.Empty)
        {
            return;
        }

        var alreadyReversed = (await repository.GetLedgerEntriesAsync(
                instructorId.Value,
                null,
                null,
                cancellationToken))
            .Any(e => e.PaymentId == payment.Id && e.Type == LedgerEntryType.Reversal);
        if (alreadyReversed)
        {
            return;
        }

        var reversal = LedgerEntry.CreateReversal(
            instructorId.Value,
            payment.Id,
            payment.Amount,
            options.Value.PlatformFeePercent,
            "payment_refunded",
            clock);
        await repository.AddAsync(reversal, cancellationToken);
    }
}
