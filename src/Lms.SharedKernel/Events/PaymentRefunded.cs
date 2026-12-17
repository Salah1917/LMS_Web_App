using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published by Payments (or by Enrollment's refund abstraction before Payments
/// is wired) after a refund completes. Enrollment revokes access on receipt.
/// </summary>
public sealed record PaymentRefunded(
    Guid RefundId,
    Guid PaymentId,
    Guid EnrollmentId,
    Guid UserId,
    Guid CourseId,
    decimal Amount,
    string Currency,
    DateTimeOffset OccurredAt) : INotification;
