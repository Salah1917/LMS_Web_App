using Lms.Modules.Users.Contracts;
using Lms.Modules.Users.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Users.Controllers;

[Route("api/admin/users")]
[ApiController]
[Authorize(Policy = "Admin")]
public sealed class AdminUsersController(UsersManager users) : ControllerBase
{
    private readonly UsersManager _users = users;

    [HttpGet]
    public async Task<ActionResult<PagedResult<AdminUserResponse>>> GetUsers(
        [FromQuery] string? role,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _users.GetAdminUsersAsync(role, status, search, page, pageSize, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(result.Error!.Description, statusCode: MapStatus(result.Error.Type), extensions: new Dictionary<string, object?> { { "code", result.Error.Code } });
    }

    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<AdminUserResponse>> UpdateStatus(Guid id, UpdateUserStatusRequest request, CancellationToken cancellationToken)
    {
        var adminId = GetUserId();
        var result = await _users.UpdateUserStatusAsync(id, request, adminId, cancellationToken);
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