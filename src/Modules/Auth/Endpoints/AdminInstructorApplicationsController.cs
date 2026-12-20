using Lms.Modules.Auth.Contracts;
using Lms.Modules.Auth.Domain;
using Lms.Modules.Auth.Security;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Auth.Endpoints;

/// <summary>
/// Admin instructor-application queue. Only holders of the admin role can list
/// or decide applications; decisions are additive (student + instructor).
/// </summary>
[ApiController]
[Route("api/admin/instructor-applications")]
[Authorize(Policy = AuthAuthorizationExtensions.AdminPolicy)]
public sealed class AdminInstructorApplicationsController(IAuthApi auth) : AuthControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? status, CancellationToken cancellationToken)
    {
        InstructorApplicationStatus? parsed = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<InstructorApplicationStatus>(status, ignoreCase: true, out var parsedStatus))
            {
                return ProblemFor(new Error("invalid_status", "Status must be pending, approved, or rejected."));
            }

            parsed = parsedStatus;
        }

        var result = await auth.GetInstructorApplicationsAsync(parsed, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Decide(
        Guid id,
        DecideInstructorApplicationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var adminUserId))
        {
            return Unauthorized();
        }

        var result = await auth.DecideInstructorApplicationAsync(request, id, adminUserId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }
}