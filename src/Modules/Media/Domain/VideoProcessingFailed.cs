using Lms.SharedKernel.Domain;
using MediatR;

namespace Lms.Modules.Media.Domain;

/// <summary>
/// Published after transcoding exhausts all retry attempts.
/// </summary>
public sealed class VideoProcessingFailed : DomainEvent, INotification
{
    public Guid LessonId { get; }
    public Guid InstructorId { get; }
    public string Error { get; }
    public int Attempts { get; }

    public VideoProcessingFailed(
        Guid lessonId,
        Guid instructorId,
        string error,
        int attempts,
        DateTimeOffset occurredAt)
        : base(occurredAt)
    {
        LessonId = lessonId;
        InstructorId = instructorId;
        Error = error;
        Attempts = attempts;
    }
}
