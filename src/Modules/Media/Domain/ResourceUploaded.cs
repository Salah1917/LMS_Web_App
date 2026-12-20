using Lms.SharedKernel.Domain;
using MediatR;

namespace Lms.Modules.Media.Domain;

/// <summary>
/// Published when an instructor attaches a downloadable resource to a lesson.
/// </summary>
public sealed class ResourceUploaded : DomainEvent, INotification
{
    public Guid ResourceId { get; }
    public Guid LessonId { get; }
    public Guid InstructorId { get; }
    public string FileName { get; }
    public long SizeBytes { get; }

    public ResourceUploaded(
        Guid resourceId,
        Guid lessonId,
        Guid instructorId,
        string fileName,
        long sizeBytes,
        DateTimeOffset occurredAt)
        : base(occurredAt)
    {
        ResourceId = resourceId;
        LessonId = lessonId;
        InstructorId = instructorId;
        FileName = fileName;
        SizeBytes = sizeBytes;
    }
}
