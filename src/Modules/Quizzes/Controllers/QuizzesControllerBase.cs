using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Claims;

namespace Lms.Modules.Quizzes.Controllers;

[ApiController]
[Authorize]
public abstract class QuizzesControllerBase : ControllerBase
{
    protected Guid GetUserId()
    {
        var value = User.FindFirstValue("user_id")
            ?? User.FindFirstValue("sub")
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }

    protected IActionResult ProblemFor(Error error) => Problem(
        statusCode: StatusFor(error),
        title: ReasonPhrases.GetReasonPhrase(StatusFor(error)),
        detail: error.Description,
        extensions: MergeMetadata(error));

    protected IActionResult ProblemFor(Error error, object extra) => Problem(
        statusCode: StatusFor(error),
        title: ReasonPhrases.GetReasonPhrase(StatusFor(error)),
        detail: error.Description,
        extensions: MergeMetadata(error, extra));

    private static Dictionary<string, object?> MergeMetadata(Error error, object? extra = null)
    {
        var result = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error.Metadata is not null)
        {
            foreach (var kv in error.Metadata) result[kv.Key] = kv.Value;
        }
        if (extra is not null)
        {
            foreach (var prop in extra.GetType().GetProperties())
            {
                result[prop.Name] = prop.GetValue(extra);
            }
        }
        return result;
    }

    protected static int StatusFor(Error error) => error.Type switch
    {
        ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };
}
