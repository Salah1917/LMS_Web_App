using Lms.Modules.Media.Contracts;
using Lms.Modules.Media.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Media.Controllers;

/// <summary>Instructor endpoints for uploading and monitoring lesson videos.</summary>
[Route("api/instructor/lessons/{lessonId:guid}/video")]
[ApiController]
[Authorize]
public sealed class InstructorVideoController(IMediaApi media) : ControllerBase
{
    private readonly IMediaApi _media = media;

    /// <summary>Issue a short-lived direct-to-storage upload URL.</summary>
    [HttpPost("upload-url")]
    [ProducesResponseType<VideoUploadUrlResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<VideoUploadUrlResponse>> CreateUploadUrl(
        Guid lessonId,
        VideoUploadUrlRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _media.CreateVideoUploadUrlAsync(lessonId, GetUserId(), request, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: Extensions(result.Error));
    }

    /// <summary>Confirm the upload and enqueue transcoding.</summary>
    [HttpPost("complete")]
    [ProducesResponseType<VideoCompleteResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VideoCompleteResponse>> CompleteUpload(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var result = await _media.CompleteVideoUploadAsync(lessonId, GetUserId(), cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status202Accepted, result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: Extensions(result.Error));
    }

    /// <summary>Read the current transcoding state and progress.</summary>
    [HttpGet]
    [ProducesResponseType<VideoStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VideoStatusResponse>> GetStatus(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var result = await _media.GetVideoStatusAsync(lessonId, GetUserId(), cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: Extensions(result.Error));
    }

    private Guid GetUserId() =>
        User.FindFirst("sub") is { Value: var sub } && Guid.TryParse(sub, out var id)
            ? id
            : throw new UnauthorizedAccessException();

    private static Dictionary<string, object?> Extensions(Error error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error.Metadata is not null)
        {
            foreach (var entry in error.Metadata)
            {
                extensions[entry.Key] = entry.Value;
            }
        }

        return extensions;
    }

    private static int MapStatus(ErrorType type) => type switch
    {
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.PayloadTooLarge => StatusCodes.Status413PayloadTooLarge,
        _ => StatusCodes.Status500InternalServerError
    };
}
