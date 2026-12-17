using Lms.Modules.Media.Contracts;
using Lms.Modules.Media.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Media.Controllers;

/// <summary>Public playback endpoint returning signed HLS playlist URLs.</summary>
[Route("api/lessons/{lessonId:guid}")]
[ApiController]
public sealed class VideosController(IMediaApi media) : ControllerBase
{
    private readonly IMediaApi _media = media;

    /// <summary>Get a signed master playlist URL for a ready lesson video.</summary>
    [HttpGet("stream")]
    [ProducesResponseType<StreamResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<StreamUnavailableResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StreamResponse>> Stream(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirst("sub") is { Value: var sub } && Guid.TryParse(sub, out var id)
            ? (Guid?)id
            : null;

        var result = await _media.GetStreamUrlAsync(lessonId, userId, cancellationToken);
        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        if (result.Error!.Code == "video_not_ready")
        {
            var state = result.Error.Metadata?["state"]?.ToString() ?? "Unknown";
            return StatusCode(StatusCodes.Status409Conflict, new StreamUnavailableResponse(lessonId, state));
        }

        return Problem(result.Error.Description, statusCode: MapStatus(result.Error.Type),
            extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code });
    }

    private static int MapStatus(ErrorType type) => type switch
    {
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };
}
