using Lms.Modules.Auth.Contracts;
using Lms.Modules.Auth.Domain;
using Lms.SharedKernel.Common;

namespace Lms.Modules.Auth;

/// <summary>
/// Public facade for the Auth module. Other modules and <c>Lms.Api</c> depend on
/// this contract only; internal domain/application/infrastructure types stay
/// private.
/// </summary>
public interface IAuthApi
{
    Task<Result<RegisterResponse>> RegisterAsync(
        RegisterRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<Result<AuthSession>> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task<Result<AuthSession>> RefreshAsync(
        string? refreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default);

    Task<int> LogoutAllAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<MessageResponse>> VerifyOtpAsync(
        VerifyOtpRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MessageResponse>> ResendOtpAsync(
        ResendOtpRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MessageResponse>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<Result<MessageResponse>> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<InstructorApplicationSummary>>> GetInstructorApplicationsAsync(
        InstructorApplicationStatus? status,
        CancellationToken cancellationToken = default);

    Task<Result<DecideInstructorApplicationResponse>> DecideInstructorApplicationAsync(
        DecideInstructorApplicationRequest request,
        Guid applicationId,
        Guid adminUserId,
        CancellationToken cancellationToken = default);

    Task<Result<AuthUserSummary>> GetUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}