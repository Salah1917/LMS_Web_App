using Lms.Modules.Users.Contracts;
using Lms.Modules.Users.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Users.Controllers;

[Route("api/users/me")]
[ApiController]
[Authorize]
public sealed class MeController(UsersManager users) : ControllerBase
{
    private readonly UsersManager _users = users;

    [HttpGet]
    public async Task<ActionResult<UserProfileResponse>> GetMe(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var result = await _users.GetMyProfileAsync(userId, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    [HttpPut]
    public async Task<ActionResult<UserProfileResponse>> UpdateMe(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var result = await _users.UpdateMyProfileAsync(userId, request, cancellationToken);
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

    private Guid GetUserId() => User.FindFirst("sub") is { Value: var sub } ? Guid.Parse(sub) : throw new UnauthorizedAccessException();
}