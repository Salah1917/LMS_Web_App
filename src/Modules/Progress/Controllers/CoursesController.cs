using Lms.Modules.Progress.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Progress.Controllers;

/// <summary>Course progress and resume endpoints.</summary>
[Route("api/courses/{courseId:guid}")]
public sealed class CoursesController(IProgressApi progress) : ProgressControllerBase
{
    private readonly IProgressApi _progress = progress;

    /// <summary>Returns derived course progress, quiz results and resume metadata.</summary>
    [HttpGet("progress")]
    [ProducesResponseType<CourseProgressResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProgress(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await _progress.GetCourseProgressAsync(userId, courseId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    /// <summary>Returns the last watched lesson or the first lesson for resume playback.</summary>
    [HttpGet("continue")]
    [ProducesResponseType<ContinueCourseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetContinue(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await _progress.GetContinueCourseAsync(userId, courseId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }
}