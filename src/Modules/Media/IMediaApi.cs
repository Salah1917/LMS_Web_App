using Lms.Modules.Media.Contracts;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Media;

/// <summary>
/// Public facade for the Media module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain, application and infrastructure types stay private.
/// </summary>
public interface IMediaApi
{
    // Instructor video authoring
    Task<Result<VideoUploadUrlResponse>> CreateVideoUploadUrlAsync(
        Guid lessonId,
        Guid instructorId,
        VideoUploadUrlRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<VideoCompleteResponse>> CompleteVideoUploadAsync(
        Guid lessonId,
        Guid instructorId,
        CancellationToken cancellationToken = default);

    Task<Result<VideoStatusResponse>> GetVideoStatusAsync(
        Guid lessonId,
        Guid instructorId,
        CancellationToken cancellationToken = default);

    // Playback
    Task<Result<StreamResponse>> GetStreamUrlAsync(
        Guid lessonId,
        Guid? userId,
        CancellationToken cancellationToken = default);

    // Lesson resources
    Task<Result<ResourceResponse>> AddResourceAsync(
        Guid lessonId,
        Guid instructorId,
        string fileName,
        string contentType,
        byte[] content,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<ResourceResponse>>> GetResourcesAsync(
        Guid lessonId,
        Guid? userId,
        CancellationToken cancellationToken = default);

    // Images
    Task<Result<ImageResponse>> AddImageAsync(
        Guid ownerId,
        string kind,
        string fileName,
        string contentType,
        byte[] content,
        CancellationToken cancellationToken = default);
}
