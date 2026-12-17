namespace Lms.Modules.Auth;

/// <summary>
/// JWT settings bound from the <c>Jwt</c> configuration section. The same
/// options configure token issuance and API token validation.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;

    public string Issuer { get; set; } = "LMS";

    public string Audience { get; set; } = "LMS";

    public int AccessTokenExpiryMinutes { get; set; } = 15;

    public int RefreshTokenExpiryDays { get; set; } = 7;
}