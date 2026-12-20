using MediatR;

namespace Lms.Modules.Courses.Domain;

/// <summary>
/// Published when a video lesson transcoding completes successfully.
/// </summary>
public sealed record VideoProcessed(
    Guid LessonId,
    Guid CourseId,
    Guid SectionId,
    string VideoUrl,
    int DurationSeconds,
    DateTimeOffset OccurredAt) : INotification;