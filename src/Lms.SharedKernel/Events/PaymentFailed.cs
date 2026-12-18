using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published by Payments when a payment intent fails. Notifications and
/// enrollment/access logic can react without referencing the Payments module.
/// </summary>
public sealed record PaymentFailed(
    Guid PaymentId,
    Guid UserId,
    Guid? CourseId,
    decimal Amount,
    string Currency,
    string? Reason,
    DateTimeOffset OccurredAt) : INotification;
