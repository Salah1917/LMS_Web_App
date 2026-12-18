using MediatR;

namespace Lms.SharedKernel.Events;

/// <summary>
/// Published when a video has been successfully transcoded. Notifications can
/// alert the instructor without referencing the Media module.
/// </summary>
public sealed record VideoProcessed(
    Guid VideoId,
    Guid LessonId,
    Guid CourseId,
    Guid InstructorId,
    string Title,
    DateTimeOffset OccurredAt) : INotification;
