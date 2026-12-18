using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published when a course is published. Notifications can alert followers
/// without referencing the Courses module.
/// </summary>
public sealed record CoursePublished(
    Guid CourseId,
    Guid InstructorId,
    string Title,
    string Slug,
    DateTimeOffset OccurredAt) : INotification;
