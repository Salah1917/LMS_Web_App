using Lms.Modules.Media.Contracts;
using Lms.Modules.Media.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Media.Controllers;

/// <summary>Image upload endpoint producing thumbnail/avatar/banner variants.</summary>
[Route("api/media")]
[ApiController]
[Authorize]
public sealed class ImagesController(IMediaApi media) : ControllerBase
{
    private readonly IMediaApi _media = media;

    /// <summary>Store an image and its three resized variants.</summary>
    [HttpPost("images")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<ImageResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ImageResponse>> UploadImage(
        [FromForm] CreateImageRequest request,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);

        var result = await _media.AddImageAsync(
            GetUserId(),
            request?.Kind ?? "thumbnail",
            file.FileName,
            file.ContentType,
            stream.ToArray(),
            cancellationToken);

        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type),
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code });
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
