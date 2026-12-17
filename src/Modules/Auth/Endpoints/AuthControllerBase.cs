using Lms.Modules.Auth.Security;
using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Claims;

namespace Lms.Modules.Auth.Endpoints;

/// <summary>
/// Shared response/cookie plumbing for Auth HTTP endpoints.
/// </summary>
[ApiController]
public abstract class AuthControllerBase : ControllerBase
{
    protected IActionResult ProblemFor(Error? error)
    {
        if (error is null)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        var status = StatusFor(error);
        if (status == StatusCodes.Status429TooManyRequests)
        {
            Response.Headers.RetryAfter = error.Code == "account_locked" ? "900" : "60";
        }

        return Problem(
            statusCode: status,
            title: ReasonPhrases.GetReasonPhrase(status),
            detail: error.Description,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }

    protected string? IpAddress => HttpContext.Connection.RemoteIpAddress?.ToString();

    protected string? UserAgent => Request.Headers.UserAgent.ToString();

    protected bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue("user_id");
        return Guid.TryParse(value, out userId);
    }

    protected void SetRefreshCookie(string token, DateTimeOffset expiresAt)
    {
        Response.Cookies.Append(RefreshTokenCookie.Name, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = RefreshTokenCookie.Path,
            Expires = expiresAt,
            IsEssential = true
        });
    }

    protected void DeleteRefreshCookie()
    {
        Response.Cookies.Delete(RefreshTokenCookie.Name, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = RefreshTokenCookie.Path
        });
    }

    private static int StatusFor(Error error) => error.Code switch
    {
        "account_locked" or "too_many_otp_attempts" or "too_many_otp_requests"
            => StatusCodes.Status429TooManyRequests,
        _ => error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest
        }
    };
}