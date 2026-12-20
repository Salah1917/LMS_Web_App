using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;

namespace Lms.Modules.Media.Domain;

/// <summary>
/// A downloadable file (PDF, ZIP, DOCX) attached to a lesson.
/// </summary>
public sealed class LessonResource : AggregateRoot<Guid>
{
    public const int MaxFileNameLength = 255;
    public const int MaxContentTypeLength = 100;
    public const int MaxKeyLength = 1000;

    // EF Core constructor
    private LessonResource() : base(Guid.Empty) { }

    private LessonResource(
        Guid id,
        Guid lessonId,
        Guid instructorId,
        string fileName,
        string contentType,
        long sizeBytes,
        string objectKey,
        DateTimeOffset createdAt)
        : base(id)
    {
        LessonId = lessonId;
        InstructorId = instructorId;
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        ObjectKey = objectKey;
        CreatedAt = createdAt;
    }

    public Guid LessonId { get; private set; }
    public Guid InstructorId { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public string ObjectKey { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    public static Result<LessonResource> Create(
        Guid lessonId,
        Guid instructorId,
        string fileName,
        string contentType,
        long sizeBytes,
        DateTimeOffset createdAt)
    {
        if (lessonId == Guid.Empty)
        {
            return Result<LessonResource>.Failure("lesson_id_required", "A lesson ID is required.");
        }
        if (instructorId == Guid.Empty)
        {
            return Result<LessonResource>.Failure("instructor_id_required", "An instructor ID is required.");
        }
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > MaxFileNameLength)
        {
            return Result<LessonResource>.Failure("file_name_invalid", "A valid file name is required.");
        }
        if (string.IsNullOrWhiteSpace(contentType) || contentType.Length > MaxContentTypeLength)
        {
            return Result<LessonResource>.Failure("content_type_invalid", "A valid content type is required.");
        }
        if (sizeBytes <= 0 || sizeBytes > MediaLimits.MaxResourceSizeBytes)
        {
            return Result<LessonResource>.Failure("file_size_invalid", "The file size is outside the allowed range.");
        }

        var safeName = fileName.Trim().Replace(' ', '_');
        if (safeName.Length > MaxFileNameLength)
        {
            safeName = safeName[..MaxFileNameLength];
        }

        var resource = new LessonResource(
            Guid.NewGuid(),
            lessonId,
            instructorId,
            fileName.Trim(),
            contentType.Trim(),
            sizeBytes,
            $"resources/{lessonId}/{Guid.NewGuid():N}/{safeName}",
            createdAt);

        resource.RaiseDomainEvent(new ResourceUploaded(
            resource.Id, lessonId, instructorId, resource.FileName, sizeBytes, createdAt));

        return Result<LessonResource>.Success(resource);
    }
}
