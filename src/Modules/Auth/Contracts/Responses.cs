namespace Lms.Modules.Auth.Contracts;

/// <summary>
/// Public account representation. Roles come from the database and are never
/// accepted from clients.
/// </summary>
public sealed record AuthUserSummary(
    Guid UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    string Status);

public sealed record RegisterResponse(
    Guid UserId,
    string Email,
    string Status,
    IReadOnlyList<string> Roles,
    bool RequiresOtp,
    Guid? InstructorApplicationId);

public sealed record AccessTokenResponse(
    string AccessToken,
    string TokenType,
    int ExpiresIn,
    AuthUserSummary? User);

public sealed record RefreshResponse(
    string AccessToken,
    string TokenType,
    int ExpiresIn,
    AuthUserSummary User);

public sealed record MessageResponse(string Message);

public sealed record InstructorApplicationSummary(
    Guid ApplicationId,
    Guid UserId,
    string UserEmail,
    string UserFullName,
    string Status,
    string? RejectionReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt,
    Guid? DecidedByUserId);

public sealed record DecideInstructorApplicationResponse(
    InstructorApplicationSummary Application,
    int RevokedRefreshTokenCount);