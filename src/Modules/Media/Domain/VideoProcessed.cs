using Lms.SharedKernel.Domain;
using MediatR;

namespace Lms.Modules.Media.Domain;

/// <summary>
/// Published when HLS transcoding completes and a video is ready to stream.
/// </summary>
public sealed class VideoProcessed : DomainEvent, INotification
{
    public Guid LessonId { get; }
    public Guid InstructorId { get; }
    public string PlaylistKey { get; }
    public int DurationSeconds { get; }
    public IReadOnlyList<string> Renditions { get; }

    public VideoProcessed(
        Guid lessonId,
        Guid instructorId,
        string playlistKey,
        int durationSeconds,
        IReadOnlyList<string> renditions,
        DateTimeOffset occurredAt)
        : base(occurredAt)
    {
        LessonId = lessonId;
        InstructorId = instructorId;
        PlaylistKey = playlistKey;
        DurationSeconds = durationSeconds;
        Renditions = renditions;
    }
}
