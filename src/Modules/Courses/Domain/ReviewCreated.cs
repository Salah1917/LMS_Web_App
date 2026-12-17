using MediatR;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Published when a review is created for a course.
/// </summary>
public sealed record ReviewCreated(
    Guid ReviewId,
    Guid CourseId,
    Guid StudentId,
    int Rating,
    DateTimeOffset OccurredAt) : INotification;