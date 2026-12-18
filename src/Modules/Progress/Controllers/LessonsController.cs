using Lms.Modules.Progress.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Progress.Controllers;

/// <summary>Lesson completion and playback-position endpoints.</summary>
[Route("api/lessons/{lessonId:guid}")]
public sealed class LessonsController(IProgressApi progress) : ProgressControllerBase
{
    private readonly IProgressApi _progress = progress;

    /// <summary>Marks a lesson completed. Idempotent.</summary>
    [HttpPost("complete")]
    [ProducesResponseType<LessonCompletionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CompleteLesson(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await _progress.CompleteLessonAsync(userId, lessonId, true, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    /// <summary>Removes a lesson completion. Idempotent.</summary>
    [HttpDelete("complete")]
    [ProducesResponseType<LessonCompletionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UncompleteLesson(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await _progress.CompleteLessonAsync(userId, lessonId, false, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    /// <summary>Records a playback position and auto-completes at 90% of the lesson.</summary>
    [HttpPut("position")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePosition(
        Guid lessonId,
        UpdatePositionRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await _progress.UpdatePositionAsync(
            userId,
            lessonId,
            request.PositionSeconds,
            cancellationToken);

        return result.IsSuccess ? NoContent() : ProblemFor(result.Error);
    }
}