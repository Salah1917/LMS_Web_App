using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published by Payments when a course purchase is confirmed. Enrollment uses it
/// to grant entitlements without referencing the Payments module.
/// </summary>
public sealed record PaymentSucceeded(
    Guid PaymentId,
    Guid UserId,
    Guid CourseId,
    decimal Amount,
    string Currency,
    DateTimeOffset OccurredAt) : INotification;
