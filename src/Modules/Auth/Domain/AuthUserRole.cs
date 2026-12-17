namespace Lms.Modules.Auth.Domain;

/// <summary>
/// Join row between <see cref="AuthUser"/> and a role. The composite key
/// (user, role) makes role assignment idempotent and prevents duplicates.
/// </summary>
public sealed class AuthUserRole
{
    private AuthUserRole()
    {
    }

    private AuthUserRole(Guid userId, string role)
    {
        UserId = userId;
        Role = role;
    }

    public Guid UserId { get; private set; }

    public string Role { get; private set; } = string.Empty;

    public AuthUser User { get; private set; } = null!;

    internal static AuthUserRole Create(Guid userId, string role) => new(userId, role);
}