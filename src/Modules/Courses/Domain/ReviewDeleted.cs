using MediatR;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Published when a review is deleted.
/// </summary>
public sealed record ReviewDeleted(
    Guid ReviewId,
    Guid CourseId,
    int DeletedRating,
    DateTimeOffset OccurredAt) : INotification;