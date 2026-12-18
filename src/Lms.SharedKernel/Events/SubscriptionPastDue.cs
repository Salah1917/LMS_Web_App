using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published by Payments when a subscription renewal payment fails and the
/// subscription enters the past-due grace period. Access can be revoked after
/// the grace period without referencing the Payments module.
/// </summary>
public sealed record SubscriptionPastDue(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    DateTimeOffset CurrentPeriodEnd,
    DateTimeOffset OccurredAt) : INotification;
