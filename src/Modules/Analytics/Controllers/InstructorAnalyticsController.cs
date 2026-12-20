using Lms.Modules.Analytics.Contracts;
using Lms.Modules.Analytics.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Lms.Modules.Analytics.Controllers;

/// <summary>Instructor-facing analytics endpoints.</summary>
[Route("api/instructor/analytics")]
[Authorize(Policy = "Instructor")]
public sealed class InstructorAnalyticsController(
    IAnalyticsApi analytics,
    ILogger<InstructorAnalyticsController> logger) : AnalyticsControllerBase
{
    /// <summary>
    /// Returns instructor overview: totals (students, courses, revenue, fees,
    /// average rating) and a 30-day enrollment trend.
    /// </summary>
    [HttpGet("overview")]
    [ProducesResponseType<InstructorOverviewResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GetOverview(
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        if (instructorId == Guid.Empty)
        {
            logger.LogWarning("Unauthenticated access to instructor analytics overview");
            return Unauthorized();
        }

        logger.LogInformation("Instructor {InstructorId} requested analytics overview", instructorId);

        var result = await analytics.GetInstructorOverviewAsync(
            instructorId,
            cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    /// <summary>
    /// Returns course analytics for a date range (<c>?from=&amp;to=</c>).
    /// Owners only; returns 403 for non-owners.
    /// </summary>
    [HttpGet("courses/{courseId:guid}")]
    [ProducesResponseType<CourseAnalyticsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GetCourseAnalytics(
        Guid courseId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        if (instructorId == Guid.Empty)
        {
            logger.LogWarning("Unauthenticated access to course analytics for {CourseId}", courseId);
            return Unauthorized();
        }

        logger.LogInformation("Instructor {InstructorId} requested course analytics for {CourseId}", instructorId, courseId);

        var result = await analytics.GetCourseAnalyticsAsync(
            instructorId,
            courseId,
            from,
            to,
            cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    /// <summary>
    /// Returns a paginated list of students enrolled in a course.
    /// Supports <c>?search=</c>, <c>?sort=</c> (name, name_desc), and
    /// <c>?format=csv</c> for CSV export. Owners only.
    /// </summary>
    [HttpGet("courses/{courseId:guid}/students")]
    [ProducesResponseType<StudentListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GetStudents(
        Guid courseId,
        [FromQuery] string? search,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? format = null,
        CancellationToken cancellationToken = default)
    {
        var instructorId = GetUserId();
        if (instructorId == Guid.Empty)
        {
            logger.LogWarning("Unauthenticated access to course students for {CourseId}", courseId);
            return Unauthorized();
        }

        logger.LogInformation("Instructor {InstructorId} requested students for {CourseId} (page={Page}, pageSize={PageSize}, format={Format})", instructorId, courseId, page, pageSize, format ?? "json");

        if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
        {
            var exportResult = await analytics.ExportCourseStudentsToCsvAsync(
                instructorId,
                courseId,
                search,
                cancellationToken);

            if (!exportResult.IsSuccess)
            {
                return ProblemFor(exportResult.Error);
            }

            var csv = exportResult.Value;
            return File(
                System.Text.Encoding.UTF8.GetBytes(csv),
                "text/csv",
                $"course-{courseId}-students.csv");
        }

        var result = await analytics.GetCourseStudentsAsync(
            instructorId,
            courseId,
            search,
            sort,
            page,
            pageSize,
            cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }
}
