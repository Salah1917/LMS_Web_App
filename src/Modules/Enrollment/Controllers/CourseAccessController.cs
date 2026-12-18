using Lms.Modules.Enrollment.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Enrollment.Controllers;

/// <summary>
/// Endpoint form of the access guard. Content modules call <c>CanAccess</c>
/// directly; this route also lets clients and tests observe the 403 decision.
/// </summary>
[Route("api/enrollments/courses")]
[ApiController]
[Authorize]
public sealed class CourseAccessController(IEnrollmentApi enrollment) : ControllerBase
{
    private readonly IEnrollmentApi _enrollment = enrollment;

    /// <summary>Returns 200 when access is allowed, otherwise 403.</summary>
    [HttpGet("{courseId:guid}/access")]
    [ProducesResponseType<CourseAccessResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CheckAccess(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var allowed = await _enrollment.CanAccess(GetUserId(), courseId, cancellationToken);
        return allowed
            ? Ok(new CourseAccessResponse(courseId, true))
            : EnrollmentProblem.Forbidden(courseId);
    }

    private Guid GetUserId() =>
        User.FindFirst("sub") is { Value: var sub } && Guid.TryParse(sub, out var id)
            ? id
            : throw new UnauthorizedAccessException();
}
