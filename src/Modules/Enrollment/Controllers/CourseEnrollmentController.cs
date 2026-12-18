using Lms.Modules.Enrollment.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Enrollment.Controllers;

/// <summary>Student enrollment endpoint for published courses.</summary>
[Route("api/courses/{courseId:guid}")]
[ApiController]
[Authorize]
public sealed class CourseEnrollmentController(IEnrollmentApi enrollment) : ControllerBase
{
    private readonly IEnrollmentApi _enrollment = enrollment;

    /// <summary>Enroll the current user in a free course.</summary>
    [HttpPost("enroll")]
    [ProducesResponseType<EnrollCourseResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EnrollCourseResponse>> Enroll(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var result = await _enrollment.EnrollInCourseAsync(courseId, GetUserId(), cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : Problem(result.Error!.Description, statusCode: EnrollmentProblem.MapStatus(result.Error.Type),
                extensions: EnrollmentProblem.Extensions(result.Error));
    }

    private Guid GetUserId() =>
        User.FindFirst("sub") is { Value: var sub } && Guid.TryParse(sub, out var id)
            ? id
            : throw new UnauthorizedAccessException();
}
