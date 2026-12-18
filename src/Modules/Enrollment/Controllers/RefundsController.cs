using Lms.Modules.Enrollment.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Lms.Modules.Enrollment.Controllers;

/// <summary>Student-initiated refund request for a purchased enrollment.</summary>
[Route("api/enrollments/{id:guid}")]
[ApiController]
[Authorize]
public sealed class RefundsController(IEnrollmentApi enrollment) : ControllerBase
{
    private readonly IEnrollmentApi _enrollment = enrollment;

    /// <summary>Request a refund when the configured policy allows it.</summary>
    [HttpPost("refund")]
    [ProducesResponseType<RefundRequestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RefundRequestResponse>> RequestRefund(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefundRequestRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _enrollment.RequestRefundAsync(id, GetUserId(), request?.Reason, cancellationToken);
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
