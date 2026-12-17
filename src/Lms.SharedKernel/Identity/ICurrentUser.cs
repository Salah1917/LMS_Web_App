namespace Lms.SharedKernel.Identity;

/// <summary>
/// Current authenticated principal, abstracted from ASP.NET Core identities.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    Guid? UserId { get; }

    string? TenantId { get; }

    string? Email { get; }

    IReadOnlyCollection<string> Roles { get; }
}