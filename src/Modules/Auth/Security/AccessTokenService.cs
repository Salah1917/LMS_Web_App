using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using Lms.Modules.Auth.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Lms.Modules.Auth.Security;

/// <summary>
/// Issues short-lived HS256 access tokens carrying the subject, email, display
/// name, token id, and the roles currently stored in the database.
/// </summary>
public sealed class AccessTokenService
{
    private readonly JwtOptions _options;
    private readonly JsonWebTokenHandler _handler = new();

    public AccessTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public (string Token, DateTimeOffset ExpiresAt) Create(AuthUser user)
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(_options.AccessTokenExpiryMinutes);

        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("user_id", user.Id.ToString()),
            new("email", user.Email),
            new("full_name", user.FullName),
            new("jti", Guid.NewGuid().ToString())
        };

        claims.AddRange(user.GetRoleNames().Select(role => new Claim("role", role)));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret)),
                SecurityAlgorithms.HmacSha256)
        };

        return (_handler.CreateToken(descriptor), expiresAt);
    }
}