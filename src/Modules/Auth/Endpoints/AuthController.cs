using Lms.Modules.Auth.Contracts;
using Lms.Modules.Auth.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Modules.Auth.Endpoints;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthApi auth) : AuthControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.RegisterAsync(request, IpAddress, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : ProblemFor(result.Error);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.LoginAsync(request, IpAddress, UserAgent, cancellationToken);
        if (!result.IsSuccess)
        {
            return ProblemFor(result.Error);
        }

        var session = result.Value;
        SetRefreshCookie(session.RefreshToken, session.RefreshTokenExpiresAt);
        return Ok(new AccessTokenResponse(
            session.AccessToken,
            "Bearer",
            SecondsUntil(session.AccessTokenExpiresAt),
            session.User));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var result = await auth.RefreshAsync(Request.Cookies[RefreshTokenCookie.Name], IpAddress, cancellationToken);
        if (!result.IsSuccess)
        {
            DeleteRefreshCookie();
            return ProblemFor(result.Error);
        }

        var session = result.Value;
        SetRefreshCookie(session.RefreshToken, session.RefreshTokenExpiresAt);
        return Ok(new RefreshResponse(
            session.AccessToken,
            "Bearer",
            SecondsUntil(session.AccessTokenExpiresAt),
            session.User));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await auth.LogoutAsync(Request.Cookies[RefreshTokenCookie.Name], cancellationToken);
        DeleteRefreshCookie();
        return Ok(new MessageResponse("Logged out"));
    }

    [HttpPost("logout-all")]
    [Authorize]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var revoked = await auth.LogoutAllAsync(userId, cancellationToken);
        DeleteRefreshCookie();
        return Ok(new MessageResponse($"Logged out of {revoked} session(s)"));
    }

    [HttpPost("verify-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyOtp(VerifyOtpRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.VerifyOtpAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    [HttpPost("resend-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> ResendOtp(ResendOtpRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.ResendOtpAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.ForgotPasswordAsync(request, IpAddress, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.ResetPasswordAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error);
    }

    private static int SecondsUntil(DateTimeOffset expiresAt) =>
        Math.Max(0, (int)Math.Ceiling((expiresAt - DateTimeOffset.UtcNow).TotalSeconds));
}