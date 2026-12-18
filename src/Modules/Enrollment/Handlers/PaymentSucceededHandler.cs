using Lms.Modules.Enrollment.Data;
using Lms.Modules.Enrollment.Domain;
using Lms.Modules.Enrollment.Services;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Events;
using Lms.SharedKernel.Time;
using MediatR;
using EnrollmentAggregate = Lms.Modules.Enrollment.Domain.Enrollment;

namespace Lms.Modules.Enrollment.Handlers;

/// <summary>
/// Grants a purchase entitlement once per payment. Duplicate deliveries are
/// ignored, making webhook retries safe.
/// </summary>
public sealed class PaymentSucceededHandler(
    IEnrollmentRepository repository,
    IAccessCache cache,
    IPublisher publisher,
    IClock clock) : INotificationHandler<PaymentSucceeded>
{
    public async Task Handle(PaymentSucceeded notification, CancellationToken cancellationToken)
    {
        var paymentId = notification.PaymentId.ToString();
        if (await repository.FindByPaymentIdAsync(paymentId, cancellationToken) is not null)
        {
            return;
        }

        if (await repository.FindByUserAndCourseAsync(
                notification.UserId,
                notification.CourseId,
                cancellationToken) is not null)
        {
            return;
        }

        var created = EnrollmentAggregate.Create(
            notification.UserId,
            notification.CourseId,
            EnrollmentSource.Purchase,
            isInstructorSelfEnrollment: false,
            paymentId,
            clock);
        if (!created.IsSuccess)
        {
            return;
        }

        var enrollment = created.Value;
        await repository.AddAsync(enrollment, cancellationToken);

        foreach (var domainEvent in enrollment.DomainEvents.ToList())
        {
            if (domainEvent is INotification message)
            {
                await publisher.Publish(message, cancellationToken);
            }
        }
        enrollment.ClearDomainEvents();

        await cache.InvalidateAsync(notification.UserId, notification.CourseId, cancellationToken);
    }
}
