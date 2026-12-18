using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published when video transcoding fails after all retries. Notifications can
/// alert the instructor without referencing the Media module.
/// </summary>
public sealed record VideoProcessingFailed(
    Guid VideoId,
    Guid LessonId,
    Guid CourseId,
    Guid InstructorId,
    string Title,
    string? Error,
    DateTimeOffset OccurredAt) : INotification;
