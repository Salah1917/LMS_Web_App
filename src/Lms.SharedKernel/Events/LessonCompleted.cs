using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published by Progress when a learner completes a lesson. Enrollment, Notifications
/// and Analytics can react without referencing the Progress module.
/// </summary>
public sealed record LessonCompleted(
    Guid UserId,
    Guid CourseId,
    Guid LessonId,
    decimal CourseProgressPercent,
    DateTimeOffset OccurredAt) : INotification;