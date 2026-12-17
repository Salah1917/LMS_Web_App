using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;

namespace Lms.Modules.Media.Domain;

/// <summary>
/// Aggregate root for a lesson video. Owns the raw upload, transcoding state,
/// progress and the generated HLS renditions.
/// </summary>
public sealed class VideoAsset : AggregateRoot<Guid>
{
    public const int MaxFileNameLength = 255;
    public const int MaxContentTypeLength = 100;
    public const int MaxErrorLength = 2000;
    public const int MaxKeyLength = 1000;

    private readonly List<VideoRendition> _renditions = [];

    // EF Core constructor
    private VideoAsset() : base(Guid.Empty) { }

    private VideoAsset(
        Guid id,
        Guid lessonId,
        Guid instructorId,
        string originalFileName,
        string contentType,
        long sizeBytes,
        string rawObjectKey,
        IClock clock)
        : base(id)
    {
        LessonId = lessonId;
        InstructorId = instructorId;
        OriginalFileName = originalFileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        RawObjectKey = rawObjectKey;
        State = VideoState.AwaitingUpload;
        ProgressPercent = 0;
        Attempts = 0;
        CreatedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;
    }

    public Guid LessonId { get; private set; }
    public Guid InstructorId { get; private set; }
    public string OriginalFileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public string RawObjectKey { get; private set; } = null!;
    public VideoState State { get; private set; }
    public int ProgressPercent { get; private set; }
    public int Attempts { get; private set; }
    public int? DurationSeconds { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? MasterPlaylistKey { get; private set; }
    public string? ThumbnailKey { get; private set; }
    public DateTimeOffset? UploadUrlExpiresAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public IReadOnlyList<VideoRendition> Renditions => _renditions.AsReadOnly();

    public bool CanRetry => State == VideoState.Failed && Attempts < MediaLimits.MaxTranscodingAttempts;

    public static Result<VideoAsset> Create(
        Guid lessonId,
        Guid instructorId,
        string originalFileName,
        string contentType,
        long sizeBytes,
        IClock clock)
    {
        if (lessonId == Guid.Empty)
        {
            return Result<VideoAsset>.Failure("lesson_id_required", "A lesson ID is required.");
        }
        if (instructorId == Guid.Empty)
        {
            return Result<VideoAsset>.Failure("instructor_id_required", "An instructor ID is required.");
        }
        if (string.IsNullOrWhiteSpace(originalFileName) || originalFileName.Length > MaxFileNameLength)
        {
            return Result<VideoAsset>.Failure("file_name_invalid", "A valid file name is required.");
        }
        if (string.IsNullOrWhiteSpace(contentType) || contentType.Length > MaxContentTypeLength)
        {
            return Result<VideoAsset>.Failure("content_type_invalid", "A valid content type is required.");
        }
        if (sizeBytes <= 0 || sizeBytes > MediaLimits.MaxVideoSizeBytes)
        {
            return Result<VideoAsset>.Failure("file_size_invalid", "The file size is outside the allowed range.");
        }

        var safeName = SanitizeFileName(originalFileName.Trim());
        var asset = new VideoAsset(
            Guid.NewGuid(),
            lessonId,
            instructorId,
            originalFileName.Trim(),
            contentType.Trim(),
            sizeBytes,
            $"raw-videos/{lessonId}/{safeName}",
            clock);

        return Result<VideoAsset>.Success(asset);
    }

    public Result IssueUploadUrl(DateTimeOffset expiresAt, IClock clock)
    {
        if (State != VideoState.AwaitingUpload)
        {
            return Result.Failure(new Error("video_upload_not_allowed", "The lesson video has already been uploaded.", ErrorType.Conflict));
        }

        UploadUrlExpiresAt = expiresAt;
        UpdatedAt = clock.UtcNow;
        return Result.Success();
    }

    public Result MarkUploaded(IClock clock)
    {
        if (State != VideoState.AwaitingUpload)
        {
            return Result.Failure(new Error("video_already_uploaded", "The lesson video has already been uploaded.", ErrorType.Conflict));
        }

        StartAttempt(clock);
        return Result.Success();
    }

    public Result BeginRetry(IClock clock)
    {
        if (Attempts >= MediaLimits.MaxTranscodingAttempts ||
            (State != VideoState.Failed && State != VideoState.Processing))
        {
            return Result.Failure(new Error("video_retry_exhausted", "The video has no remaining transcoding attempts.", ErrorType.Conflict));
        }

        StartAttempt(clock);
        return Result.Success();
    }

    public void UpdateProgress(int progressPercent, IClock clock)
    {
        if (State != VideoState.Processing)
        {
            return;
        }

        ProgressPercent = Math.Clamp(progressPercent, 0, 100);
        UpdatedAt = clock.UtcNow;
    }

    public Result MarkReady(
        string masterPlaylistKey,
        int durationSeconds,
        string? thumbnailKey,
        IReadOnlyList<RenditionDescriptor> renditions,
        IClock clock)
    {
        if (State != VideoState.Processing)
        {
            return Result.Failure(new Error("video_not_processing", "The video is not currently processing.", ErrorType.Conflict));
        }
        if (string.IsNullOrWhiteSpace(masterPlaylistKey))
        {
            return Result.Failure(new Error("playlist_key_required", "A master playlist key is required.", ErrorType.Validation));
        }
        if (durationSeconds <= 0)
        {
            return Result.Failure(new Error("duration_invalid", "A positive duration is required.", ErrorType.Validation));
        }

        State = VideoState.Ready;
        ProgressPercent = 100;
        DurationSeconds = durationSeconds;
        MasterPlaylistKey = masterPlaylistKey;
        ThumbnailKey = thumbnailKey;
        ErrorMessage = null;
        CompletedAt = clock.UtcNow;
        UpdatedAt = clock.UtcNow;

        _renditions.Clear();
        foreach (var rendition in renditions)
        {
            _renditions.Add(VideoRendition.Create(Id, rendition.Label, rendition.Width, rendition.Height, rendition.PlaylistKey));
        }

        RaiseDomainEvent(new VideoProcessed(
            LessonId,
            InstructorId,
            masterPlaylistKey,
            durationSeconds,
            renditions.Select(r => r.Label).ToList(),
            clock.UtcNow));

        return Result.Success();
    }

    public Result MarkFailed(string error, IClock clock)
    {
        if (State != VideoState.Processing)
        {
            return Result.Failure(new Error("video_not_processing", "The video is not currently processing.", ErrorType.Conflict));
        }

        State = VideoState.Failed;
        ErrorMessage = string.IsNullOrWhiteSpace(error) ? "Transcoding failed." : error.Trim();
        if (ErrorMessage.Length > MaxErrorLength)
        {
            ErrorMessage = ErrorMessage[..MaxErrorLength];
        }
        ProgressPercent = 0;
        UpdatedAt = clock.UtcNow;

        RaiseDomainEvent(new VideoProcessingFailed(
            LessonId,
            InstructorId,
            ErrorMessage,
            Attempts,
            clock.UtcNow));

        return Result.Success();
    }

    public void ClearRenditions()
    {
        _renditions.Clear();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void StartAttempt(IClock clock)
    {
        State = VideoState.Processing;
        Attempts++;
        ProgressPercent = 0;
        ErrorMessage = null;
        CompletedAt = null;
        UpdatedAt = clock.UtcNow;
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = fileName.Select(c => invalid.Contains(c) || c == ' ' ? '_' : c).ToArray();
        var sanitized = new string(chars);
        return sanitized.Length > MaxFileNameLength ? sanitized[..MaxFileNameLength] : sanitized;
    }
}
