using Lms.Modules.Courses.Contracts;
using Lms.Modules.Courses.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Courses.Controllers;

/// <summary>
/// Course review endpoints (public read, student write).
/// </summary>
[Route("api/courses/{courseId:guid}/reviews")]
[ApiController]
public sealed class ReviewsController(ICoursesApi courses) : ControllerBase
{
    private readonly ICoursesApi _courses = courses;

    /// <summary>
    /// Get reviews for a course (public).
    /// </summary>
    [HttpGet]
    [ProducesResponseType<ReviewsListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewsListResponse>> GetReviews(
        Guid courseId,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _courses.GetCourseReviewsAsync(courseId, sort, page, pageSize, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Create a review for a course (enrolled students only).
    /// </summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType<ReviewResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ReviewResponse>> CreateReview(
        Guid courseId,
        CreateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var studentId = GetUserId();
        var result = await _courses.CreateReviewAsync(courseId, studentId, request, cancellationToken);
        return result.IsSuccess
            ? Created($"/api/courses/{courseId}/reviews/{result.Value.Id}", result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Update a review (author only).
    /// </summary>
    [HttpPut("{reviewId:guid}")]
    [Authorize]
    [ProducesResponseType<ReviewResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ReviewResponse>> UpdateReview(
        Guid courseId,
        Guid reviewId,
        UpdateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var studentId = GetUserId();
        var result = await _courses.UpdateReviewAsync(reviewId, studentId, request, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    /// <summary>
    /// Delete a review (author only).
    /// </summary>
    [HttpDelete("{reviewId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> DeleteReview(
        Guid courseId,
        Guid reviewId,
        CancellationToken cancellationToken = default)
    {
        var studentId = GetUserId();
        var result = await _courses.DeleteReviewAsync(reviewId, studentId, cancellationToken);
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