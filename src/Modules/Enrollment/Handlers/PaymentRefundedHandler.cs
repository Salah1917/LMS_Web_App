using Lms.Modules.Enrollment.Data;
using Lms.Modules.Enrollment.Services;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;

namespace Lms.Modules.Enrollment.Handlers;

/// <summary>Revokes access when a payment is refunded. Safe to replay.</summary>
public sealed class PaymentRefundedHandler(
    IEnrollmentRepository repository,
    IAccessCache cache,
    IPublisher publisher,
    IClock clock) : INotificationHandler<PaymentRefunded>
{
    public async Task Handle(PaymentRefunded notification, CancellationToken cancellationToken)
    {
        var enrollment =
            await repository.FindByPaymentIdAsync(notification.PaymentId.ToString(), cancellationToken)
            ?? (notification.EnrollmentId != Guid.Empty
                ? await repository.FindByIdAsync(notification.EnrollmentId, cancellationToken)
                : null)
            ?? await repository.FindByUserAndCourseAsync(
                notification.UserId,
                notification.CourseId,
                cancellationToken);

        if (enrollment is null || !enrollment.HasAccess)
        {
            return;
        }

        var revoked = enrollment.Revoke("payment_refunded", clock);
        if (!revoked.IsSuccess)
        {
            return;
        }

        await repository.SaveChangesAsync(cancellationToken);

        foreach (var domainEvent in enrollment.DomainEvents.ToList())
        {
            if (domainEvent is INotification message)
            {
                await publisher.Publish(message, cancellationToken);
            }
        }
        enrollment.ClearDomainEvents();

        await cache.InvalidateAsync(enrollment.UserId, enrollment.CourseId, cancellationToken);
    }
}
