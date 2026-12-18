using System.Security.Claims;
using Lms.Modules.Analytics.Contracts;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Analytics.Controllers;

/// <summary>Shared authentication and ProblemDetails plumbing for Analytics endpoints.</summary>
[ApiController]
[Authorize]
public abstract class AnalyticsControllerBase : ControllerBase
{
    /// <summary>
    /// Derives the current user id from the auth claims. Test tokens carry
    /// <c>X-Test-User-Id</c> mapped to <c>sub</c>/<c>user_id</c>/NameIdentifier.
    /// </summary>
    protected Guid GetUserId()
    {
        var value = User.FindFirstValue("user_id")
            ?? User.FindFirstValue("sub")
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }

    protected IActionResult ProblemFor(Error? error) =>
        error is null
            ? Problem(statusCode: StatusCodes.Status500InternalServerError)
            : Problem(
                statusCode: AnalyticsProblem.MapStatus(error.Type),
                title: AnalyticsProblem.ReasonPhrase(AnalyticsProblem.MapStatus(error.Type)),
                detail: error.Description,
                extensions: AnalyticsProblem.Extensions(error));
}

/// <summary>Shared ProblemDetails mapping for Analytics endpoints.</summary>
internal static class AnalyticsProblem
{
    public static Dictionary<string, object?> Extensions(Error error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error.Metadata is not null)
        {
            foreach (var entry in error.Metadata)
            {
                extensions[entry.Key] = entry.Value;
            }
        }

        return extensions;
    }

    public static int MapStatus(ErrorType type) => type switch
    {
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.PaymentRequired => StatusCodes.Status402PaymentRequired,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status500InternalServerError
    };

    public static string ReasonPhrase(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "Bad Request",
        StatusCodes.Status401Unauthorized => "Unauthorized",
        StatusCodes.Status403Forbidden => "Forbidden",
        StatusCodes.Status404NotFound => "Not Found",
        StatusCodes.Status409Conflict => "Conflict",
        StatusCodes.Status422UnprocessableEntity => "Unprocessable Entity",
        StatusCodes.Status500InternalServerError => "Internal Server Error",
        _ => statusCode.ToString()
    };
}
