using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published when a learner enrolls in a course. Notifications can send a
/// welcome email without referencing the Enrollment module.
/// </summary>
public sealed record CourseEnrolled(
    Guid EnrollmentId,
    Guid UserId,
    Guid CourseId,
    DateTimeOffset OccurredAt) : INotification;
