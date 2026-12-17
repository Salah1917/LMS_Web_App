namespace Lms.Modules.Users.Domain;

/// <summary>
/// Join entity for the many-to-many profile/role relationship. The composite
/// key prevents duplicate roles and makes role lookups direct.
/// </summary>
public sealed class UserProfileRole
{
    private UserProfileRole()
    {
    }

    private UserProfileRole(Guid userId, string role)
    {
        UserId = userId;
        Role = role;
    }

    public Guid UserId { get; private set; }

    public string Role { get; private set; } = string.Empty;

    public UserProfile User { get; private set; } = null!;

    public static UserProfileRole Create(Guid userId, string role) => new(userId, role);
}