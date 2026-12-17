namespace Lms.Modules.Auth.Contracts;

/// <summary>
/// Access/refresh token pair for the API layer. The HTTP layer stores the
/// refresh token in an httpOnly cookie; it must not be serialized to clients.
/// </summary>
public sealed record AuthSession(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    AuthUserSummary User);