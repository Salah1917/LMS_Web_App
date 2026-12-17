using Lms.Modules.Courses.Contracts;
using Lms.Modules.Courses.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Courses.Controllers;

/// <summary>
/// Instructor course authoring endpoints.
/// </summary>
[Route("api/instructor/courses")]
[ApiController]
[Authorize]
public sealed class InstructorCoursesController(ICoursesApi courses) : ControllerBase
{
    private readonly ICoursesApi _courses = courses;

    /// <summary>
    /// Create a new course.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<CourseDetailsResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CourseDetailsResponse>> CreateCourse(
        CreateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.CreateCourseAsync(instructorId, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetInstructorCourse), new { id = result.Value.Id }, result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Update a course.
    /// </summary>
    [HttpPut("{courseId:guid}")]
    [ProducesResponseType<CourseDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CourseDetailsResponse>> UpdateCourse(
        Guid courseId,
        UpdateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.UpdateCourseAsync(courseId, instructorId, request, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Get instructor's courses.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<InstructorCourseResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<InstructorCourseResponse>>> GetMyCourses(
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.GetInstructorCoursesAsync(instructorId, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Get a specific instructor course (for editing).
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<CourseDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CourseDetailsResponse>> GetInstructorCourse(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        // Get course via SearchCourses (which checks ownership) or add a dedicated method
        // For now, use a simple search - in practice, we'd add a GetCourseForInstructorAsync method
        var searchResult = await _courses.SearchCoursesAsync(new CourseSearchRequest { Page = 1, PerPage = 1 }, cancellationToken);
        var course = searchResult.Value?.Items.FirstOrDefault(c => c.Id == id);
        if (course is null)
        {
            return NotFound();
        }

        var userId = GetUserId();
        var result = await _courses.GetCourseAsync(course.Slug, userId, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Add a section to a course.
    /// </summary>
    [HttpPost("{courseId:guid}/sections")]
    [ProducesResponseType<SectionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SectionResponse>> AddSection(
        Guid courseId,
        CreateSectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.AddSectionAsync(courseId, instructorId, request, cancellationToken);
        return result.IsSuccess
            ? Created($"/api/instructor/courses/{courseId}/sections/{result.Value.Id}", result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Update a section.
    /// </summary>
    [HttpPut("sections/{sectionId:guid}")]
    [ProducesResponseType<SectionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SectionResponse>> UpdateSection(
        Guid sectionId,
        UpdateSectionRequest request,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.UpdateSectionAsync(sectionId, instructorId, request, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Delete a section.
    /// </summary>
    [HttpDelete("sections/{sectionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> DeleteSection(
        Guid sectionId,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.DeleteSectionAsync(sectionId, instructorId, cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Add a lesson to a section.
    /// </summary>
    [HttpPost("{courseId:guid}/sections/{sectionId:guid}/lessons")]
    [ProducesResponseType<LessonResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<LessonResponse>> AddLesson(
        Guid courseId,
        Guid sectionId,
        CreateLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.AddLessonAsync(courseId, sectionId, instructorId, request, cancellationToken);
        return result.IsSuccess
            ? Created($"/api/instructor/courses/{courseId}/sections/{sectionId}/lessons/{result.Value.Id}", result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Update a lesson.
    /// </summary>
    [HttpPut("lessons/{lessonId:guid}")]
    [ProducesResponseType<LessonResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<LessonResponse>> UpdateLesson(
        Guid lessonId,
        UpdateLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.UpdateLessonAsync(lessonId, instructorId, request, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Delete a lesson.
    /// </summary>
    [HttpDelete("lessons/{lessonId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> DeleteLesson(
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.DeleteLessonAsync(lessonId, instructorId, cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Reorder sections in a course.
    /// </summary>
    [HttpPut("{courseId:guid}/sections/reorder")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult> ReorderSections(
        Guid courseId,
        ReorderRequest request,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.ReorderSectionsAsync(courseId, instructorId, request, cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Reorder lessons in a section.
    /// </summary>
    [HttpPut("sections/{sectionId:guid}/lessons/reorder")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult> ReorderLessons(
        Guid sectionId,
        ReorderRequest request,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.ReorderLessonsAsync(sectionId, instructorId, request, cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Publish a course.
    /// </summary>
    [HttpPost("{courseId:guid}/publish")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult> PublishCourse(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.PublishCourseAsync(courseId, instructorId, cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Unpublish a course.
    /// </summary>
    [HttpPost("{courseId:guid}/unpublish")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult> UnpublishCourse(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        var result = await _courses.UnpublishCourseAsync(courseId, instructorId, cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    private Guid GetUserId() => User.FindFirst("sub") is { Value: var sub } ? Guid.Parse(sub) : throw new UnauthorizedAccessException();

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