using MediatR;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Published when a review is updated.
/// </summary>
public sealed record ReviewUpdated(
    Guid ReviewId,
    Guid CourseId,
    int OldRating,
    int NewRating,
    DateTimeOffset OccurredAt) : INotification;