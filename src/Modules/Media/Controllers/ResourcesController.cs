using Lms.Modules.Media.Contracts;
using Lms.Modules.Media.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Media.Controllers;

/// <summary>Instructor upload and student download endpoints for lesson resources.</summary>
[Route("api")]
[ApiController]
public sealed class ResourcesController(IMediaApi media) : ControllerBase
{
    private readonly IMediaApi _media = media;

    /// <summary>Upload a PDF, ZIP or DOCX resource for a lesson.</summary>
    [HttpPost("instructor/lessons/{lessonId:guid}/resources")]
    [Authorize]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<ResourceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ResourceResponse>> UploadResource(
        Guid lessonId,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        var content = await ReadAsync(file, cancellationToken);
        var result = await _media.AddResourceAsync(
            lessonId,
            GetUserId(),
            file.FileName,
            file.ContentType,
            content,
            cancellationToken);

        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type),
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code });
    }

    /// <summary>List resources with short-lived signed download URLs.</summary>
    [HttpGet("lessons/{lessonId:guid}/resources")]
    [ProducesResponseType<IReadOnlyList<ResourceResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<ResourceResponse>>> ListResources(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirst("sub") is { Value: var sub } && Guid.TryParse(sub, out var id)
            ? (Guid?)id
            : null;

        var result = await _media.GetResourcesAsync(lessonId, userId, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type),
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code });
    }

    private static async Task<byte[]> ReadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);
        return stream.ToArray();
    }

    private Guid GetUserId() =>
        User.FindFirst("sub") is { Value: var sub } && Guid.TryParse(sub, out var id)
            ? id
            : throw new UnauthorizedAccessException();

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
