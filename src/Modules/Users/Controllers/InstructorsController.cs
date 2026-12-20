using Lms.Modules.Users.Contracts;
using Lms.Modules.Users.Services;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Users.Controllers;

[Route("api/instructors")]
[ApiController]
public sealed class InstructorsController(UsersManager users) : ControllerBase
{
    private readonly UsersManager _users = users;

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PublicInstructorResponse>> GetInstructor(Guid id, CancellationToken cancellationToken)
    {
        var result = await _users.GetInstructorAsync(id, cancellationToken);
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
}