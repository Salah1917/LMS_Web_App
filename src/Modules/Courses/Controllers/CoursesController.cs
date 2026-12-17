using Lms.Modules.Courses.Contracts;
using Lms.Modules.Courses.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Courses.Controllers;

/// <summary>
/// Public course browsing and search endpoints.
/// </summary>
[Route("api/courses")]
[ApiController]
public sealed class CoursesController(ICoursesApi courses) : ControllerBase
{
    private readonly ICoursesApi _courses = courses;

    /// <summary>
    /// Search and filter courses.
    /// </summary>
    /// <param name="request">Search and filter parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Paginated list of courses.</returns>
    [HttpGet]
    [ProducesResponseType<CourseListResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CourseListResponse>> SearchCourses(
        [FromQuery] CourseSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _courses.SearchCoursesAsync(request, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Get course details by slug.
    /// </summary>
    /// <param name="slug">Course slug.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Course details.</returns>
    [HttpGet("{slug}")]
    [ProducesResponseType<CourseDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDetailsResponse>> GetCourse(
        string slug,
        CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirst("sub") is { Value: var sub } ? Guid.Parse(sub) : (Guid?)null;
        var result = await _courses.GetCourseAsync(slug, userId, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Get lesson preview (signed streaming URL).
    /// </summary>
    /// <param name="lessonId">Lesson ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Lesson preview with streaming URL.</returns>
    [HttpGet("lessons/{lessonId:guid}/preview")]
    [ProducesResponseType<LessonPreviewResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LessonPreviewResponse>> GetLessonPreview(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var result = await _courses.GetLessonPreviewAsync(lessonId, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    private static int MapStatus(ErrorType type) => type switch
    {
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };
}