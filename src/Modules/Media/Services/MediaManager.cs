using Lms.Modules.Media.Contracts;
using Lms.Modules.Media.Data;
using Lms.Modules.Media.Domain;
using Lms.SharedKernel.Common;
using Lms.SharedKernel.Domain;
using Lms.SharedKernel.Time;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Media.Services;

/// <summary>
/// Application facade implementing <see cref="IMediaApi"/>. Controllers stay thin;
/// cross-module concerns are reached only through <see cref="ILessonAccessGuard"/>.
/// </summary>
public sealed class MediaManager(
    IMediaRepository repository,
    IObjectStorage storage,
    IFileValidator validator,
    ITranscodingQueue queue,
    ILessonAccessGuard access,
    IImageProcessor imageProcessor,
    IPublisher publisher,
    IClock clock,
    ILogger<MediaManager> logger) : IMediaApi
{
    private readonly ILogger<MediaManager> _logger = logger;
    // ==================== Instructor video authoring ====================

    public async Task<Result<VideoUploadUrlResponse>> CreateVideoUploadUrlAsync(
        Guid lessonId,
        Guid instructorId,
        VideoUploadUrlRequest request,
        CancellationToken cancellationToken = default)
    {
        var ownerCheck = await EnsureInstructorAsync(lessonId, instructorId, cancellationToken);
        if (!ownerCheck.IsSuccess)
        {
            return Fail<VideoUploadUrlResponse>(ownerCheck.Error!);
        }

        if (request is null || string.IsNullOrWhiteSpace(request.FileName))
        {
            return Fail<VideoUploadUrlResponse>("file_name_required", "A file name is required.", ErrorType.Validation);
        }
        if (string.IsNullOrWhiteSpace(request.ContentType))
        {
            return Fail<VideoUploadUrlResponse>("content_type_required", "A content type is required.", ErrorType.Validation);
        }

        var validation = validator.ValidateVideo(request.FileName, request.ContentType, request.SizeBytes);
        if (!validation.IsSuccess)
        {
            _logger.LogWarning("Video upload validation failed for lesson {LessonId}: {Error}", lessonId, validation.Error);
            return Fail<VideoUploadUrlResponse>(validation.Error!);
        }

        var video = await repository.FindVideoByLessonIdAsync(lessonId, cancellationToken);
        if (video is null)
        {
            var created = VideoAsset.Create(
                lessonId,
                instructorId,
                request.FileName,
                request.ContentType,
                request.SizeBytes,
                clock);
            if (!created.IsSuccess)
            {
                return Fail<VideoUploadUrlResponse>(created.Error!);
            }

            video = created.Value;
            await repository.AddVideoAsync(video, cancellationToken);
        }
        else if (video.State != VideoState.AwaitingUpload)
        {
            return Fail<VideoUploadUrlResponse>(
                "video_upload_not_allowed",
                "The lesson video has already been uploaded.",
                ErrorType.Conflict);
        }

        var presigned = await storage.CreateUploadUrlAsync(
            video.RawObjectKey,
            video.ContentType,
            video.SizeBytes,
            MediaLimits.UploadUrlTtl,
            cancellationToken);

        var issued = video.IssueUploadUrl(presigned.ExpiresAt, clock);
        if (!issued.IsSuccess)
        {
            return Fail<VideoUploadUrlResponse>(issued.Error!);
        }

        await repository.SaveChangesAsync(cancellationToken);
        await PublishEventsAsync(video, cancellationToken);

        _logger.LogInformation("Upload URL issued for lesson {LessonId} video {VideoId}", lessonId, video.Id);

        return Result<VideoUploadUrlResponse>.Success(new VideoUploadUrlResponse(
            lessonId,
            presigned.Url,
            video.RawObjectKey,
            presigned.Method,
            presigned.ExpiresAt,
            MediaLimits.MaxVideoSizeBytes));
    }

    public async Task<Result<VideoCompleteResponse>> CompleteVideoUploadAsync(
        Guid lessonId,
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        var ownerCheck = await EnsureInstructorAsync(lessonId, instructorId, cancellationToken);
        if (!ownerCheck.IsSuccess)
        {
            return Fail<VideoCompleteResponse>(ownerCheck.Error!);
        }

        var video = await repository.FindVideoByLessonIdAsync(lessonId, cancellationToken);
        if (video is null)
        {
            return Fail<VideoCompleteResponse>("video_not_found", "No video upload was started for this lesson.", ErrorType.NotFound);
        }

        if (!await storage.ExistsAsync(video.RawObjectKey, cancellationToken))
        {
            return Fail<VideoCompleteResponse>("video_object_missing", "The uploaded object was not found in storage.", ErrorType.Conflict);
        }

        var uploaded = video.MarkUploaded(clock);
        if (!uploaded.IsSuccess)
        {
            return Fail<VideoCompleteResponse>(uploaded.Error!);
        }

        await repository.SaveChangesAsync(cancellationToken);
        await queue.EnqueueAsync(lessonId, cancellationToken);
        await PublishEventsAsync(video, cancellationToken);

        return Result<VideoCompleteResponse>.Success(new VideoCompleteResponse(
            lessonId,
            video.State.ToString(),
            lessonId.ToString(),
            clock.UtcNow));
    }

    public async Task<Result<VideoStatusResponse>> GetVideoStatusAsync(
        Guid lessonId,
        Guid instructorId,
        CancellationToken cancellationToken = default)
    {
        var ownerCheck = await EnsureInstructorAsync(lessonId, instructorId, cancellationToken);
        if (!ownerCheck.IsSuccess)
        {
            return Fail<VideoStatusResponse>(ownerCheck.Error!);
        }

        var video = await repository.FindVideoByLessonIdAsync(lessonId, cancellationToken);
        if (video is null)
        {
            return Fail<VideoStatusResponse>("video_not_found", "No video upload was started for this lesson.", ErrorType.NotFound);
        }

        return Result<VideoStatusResponse>.Success(MapStatus(video));
    }

    // ==================== Playback ====================

    public async Task<Result<StreamResponse>> GetStreamUrlAsync(
        Guid lessonId,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var video = await repository.FindVideoByLessonIdAsync(lessonId, cancellationToken);
        if (video is null)
        {
            return Fail<StreamResponse>("stream_not_found", "No video is available for this lesson.", ErrorType.NotFound);
        }

        if (!await HasReadAccessAsync(lessonId, userId, cancellationToken))
        {
            return Fail<StreamResponse>("stream_forbidden", "You do not have access to this lesson.", ErrorType.Forbidden);
        }

        if (video.State != VideoState.Ready || string.IsNullOrWhiteSpace(video.MasterPlaylistKey))
        {
            return NotReady(video.State);
        }

        string playlistUrl;
        try
        {
            playlistUrl = await storage.CreateReadUrlAsync(
                video.MasterPlaylistKey,
                MediaLimits.StreamUrlTtl,
                cancellationToken);
        }
        catch (KeyNotFoundException)
        {
            return NotReady(video.State);
        }

        return Result<StreamResponse>.Success(new StreamResponse(
            lessonId,
            playlistUrl,
            clock.UtcNow.Add(MediaLimits.StreamUrlTtl)));
    }

    // ==================== Lesson resources ====================

    public async Task<Result<ResourceResponse>> AddResourceAsync(
        Guid lessonId,
        Guid instructorId,
        string fileName,
        string contentType,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        var ownerCheck = await EnsureInstructorAsync(lessonId, instructorId, cancellationToken);
        if (!ownerCheck.IsSuccess)
        {
            return Fail<ResourceResponse>(ownerCheck.Error!);
        }

        var validation = validator.ValidateResource(fileName, contentType, content.Length, content);
        if (!validation.IsSuccess)
        {
            return Fail<ResourceResponse>(validation.Error!);
        }

        var created = LessonResource.Create(lessonId, instructorId, fileName, contentType, content.Length, clock.UtcNow);
        if (!created.IsSuccess)
        {
            return Fail<ResourceResponse>(created.Error!);
        }

        var resource = created.Value;
        await storage.PutAsync(resource.ObjectKey, content, contentType, cancellationToken);
        await repository.AddResourceAsync(resource, cancellationToken);
        await PublishEventsAsync(resource, cancellationToken);

        return Result<ResourceResponse>.Success(await MapResourceAsync(resource, cancellationToken));
    }

    public async Task<Result<IReadOnlyList<ResourceResponse>>> GetResourcesAsync(
        Guid lessonId,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        if (!await HasReadAccessAsync(lessonId, userId, cancellationToken))
        {
            return Fail<IReadOnlyList<ResourceResponse>>("resources_forbidden", "You do not have access to this lesson.", ErrorType.Forbidden);
        }

        var resources = await repository.GetResourcesByLessonAsync(lessonId, cancellationToken);
        var responses = new List<ResourceResponse>(resources.Count);
        foreach (var resource in resources)
        {
            responses.Add(await MapResourceAsync(resource, cancellationToken));
        }

        return Result<IReadOnlyList<ResourceResponse>>.Success(responses);
    }

    // ==================== Images ====================

    public async Task<Result<ImageResponse>> AddImageAsync(
        Guid ownerId,
        string kind,
        string fileName,
        string contentType,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<ImageKind>(kind, ignoreCase: true, out var parsedKind))
        {
            return Fail<ImageResponse>("image_kind_invalid", "Unknown image kind.", ErrorType.Validation);
        }

        var validation = validator.ValidateImage(contentType, content.Length, content);
        if (!validation.IsSuccess)
        {
            return Fail<ImageResponse>(validation.Error!);
        }

        var created = ImageAsset.Create(ownerId, parsedKind, fileName, contentType, content.Length, clock.UtcNow);
        if (!created.IsSuccess)
        {
            return Fail<ImageResponse>(created.Error!);
        }

        var image = created.Value;
        await storage.PutAsync(image.OriginalObjectKey, content, contentType, cancellationToken);

        var processed = await imageProcessor.CreateVariantsAsync(content, cancellationToken);
        var variants = new List<ImageVariant>(processed.Count);
        foreach (var variant in processed)
        {
            var key = $"images/{parsedKind.ToString().ToLowerInvariant()}/{image.Id}/{variant.Label}.jpg";
            await storage.PutAsync(key, variant.Content, variant.ContentType, cancellationToken);
            variants.Add(ImageVariant.Create(image.Id, variant.Label, variant.Width, variant.Height, key));
        }

        image.SetVariants(variants);
        await repository.AddImageAsync(image, cancellationToken);
        await PublishEventsAsync(image, cancellationToken);

        var variantResponses = new List<ImageVariantResponse>(variants.Count);
        foreach (var variant in variants)
        {
            var url = await storage.CreateReadUrlAsync(variant.ObjectKey, MediaLimits.ResourceUrlTtl, cancellationToken);
            variantResponses.Add(new ImageVariantResponse(variant.Label, url, variant.Width, variant.Height));
        }

        var originalUrl = await storage.CreateReadUrlAsync(image.OriginalObjectKey, MediaLimits.ResourceUrlTtl, cancellationToken);
        return Result<ImageResponse>.Success(new ImageResponse(
            image.Id,
            image.Kind.ToString(),
            originalUrl,
            variantResponses,
            image.CreatedAt));
    }

    // ==================== Helpers ====================

    private async Task<Result> EnsureInstructorAsync(
        Guid lessonId,
        Guid instructorId,
        CancellationToken cancellationToken)
    {
        if (!await access.IsLessonInstructorAsync(lessonId, instructorId, cancellationToken))
        {
            return Result.Failure(new Error(
                "lesson_owner_only",
                "Only the lesson owner can perform this action.",
                ErrorType.Forbidden));
        }

        return Result.Success();
    }

    private async Task<bool> HasReadAccessAsync(
        Guid lessonId,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        if (userId.HasValue)
        {
            if (await access.IsLessonInstructorAsync(lessonId, userId.Value, cancellationToken))
            {
                return true;
            }
            if (await access.CanStudentAccessAsync(lessonId, userId.Value, cancellationToken))
            {
                return true;
            }
        }

        return await access.IsPreviewLessonAsync(lessonId, cancellationToken);
    }

    private async Task<ResourceResponse> MapResourceAsync(
        LessonResource resource,
        CancellationToken cancellationToken)
    {
        var expiresAt = clock.UtcNow.Add(MediaLimits.ResourceUrlTtl);
        var url = await storage.CreateReadUrlAsync(resource.ObjectKey, MediaLimits.ResourceUrlTtl, cancellationToken);
        return new ResourceResponse(
            resource.Id,
            resource.LessonId,
            resource.FileName,
            resource.ContentType,
            resource.SizeBytes,
            url,
            expiresAt,
            resource.CreatedAt);
    }

    private static VideoStatusResponse MapStatus(VideoAsset video) => new(
        video.LessonId,
        video.State.ToString(),
        video.ProgressPercent,
        video.DurationSeconds,
        video.ErrorMessage,
        video.Attempts,
        video.Renditions
            .Select(r => new RenditionResponse(r.Label, r.Width, r.Height))
            .ToList());

    private static Result<StreamResponse> NotReady(VideoState state) =>
        Result<StreamResponse>.Failure(new Error(
            "video_not_ready",
            $"The lesson video is {state.ToString().ToLowerInvariant()}.",
            ErrorType.Conflict,
            new Dictionary<string, object?> { ["state"] = state.ToString() }));

    private async Task PublishEventsAsync(AggregateRoot<Guid> aggregate, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in aggregate.DomainEvents.ToList())
        {
            if (domainEvent is INotification notification)
            {
                await publisher.Publish(notification, cancellationToken);
            }
        }

        aggregate.ClearDomainEvents();
    }

    private static Result<T> Fail<T>(Error error) => Result<T>.Failure(error);

    private static Result<T> Fail<T>(string code, string description, ErrorType type = ErrorType.Failure) =>
        Result<T>.Failure(new Error(code, description, type));
}
