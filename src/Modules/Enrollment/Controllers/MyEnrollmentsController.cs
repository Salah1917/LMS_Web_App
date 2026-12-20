using Lms.Modules.Enrollment.Contracts;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Enrollment.Controllers;

/// <summary>Learner's My Learning list with batched progress and course lookups.</summary>
[Route("api/enrollments")]
[ApiController]
[Authorize]
public sealed class MyEnrollmentsController(IEnrollmentApi enrollment) : ControllerBase
{
    private readonly IEnrollmentApi _enrollment = enrollment;

    /// <summary>List current user's enrollments, sorted by last activity.</summary>
    [HttpGet("me")]
    [ProducesResponseType<PagedResult<MyEnrollmentResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagedResult<MyEnrollmentResponse>>> GetMyEnrollments(
        [FromQuery] string? status = "all",
        [FromQuery] int page = 1,
        [FromQuery(Name = "page_size")] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _enrollment.GetMyEnrollmentsAsync(GetUserId(), status, page, pageSize, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: EnrollmentProblem.MapStatus(result.Error.Type),
                extensions: EnrollmentProblem.Extensions(result.Error));
    }

    private Guid GetUserId() =>
        User.FindFirst("sub") is { Value: var sub } && Guid.TryParse(sub, out var id)
            ? id
            : throw new UnauthorizedAccessException();
}
