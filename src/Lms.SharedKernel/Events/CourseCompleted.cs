using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published by Progress when a learner's course progress reaches 100%. Consumers
/// (for example Certificates) can issue a certificate without referencing Progress.
/// </summary>
public sealed record CourseCompleted(
    Guid UserId,
    Guid CourseId,
    decimal ProgressPercent,
    DateTimeOffset OccurredAt) : INotification;