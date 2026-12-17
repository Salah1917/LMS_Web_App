namespace Lms.Modules.Auth.Entities;

using Lms.Modules.Auth.Domain;

/// <summary>
/// One refresh token in a rotation family. Only the token hash is persisted.
/// </summary>
public sealed class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public Guid FamilyId { get; set; } = Guid.NewGuid();

    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset ExpiresAt { get; set; }

    public string? CreatedByIp { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public string? RevokedReason { get; set; }

    public Guid? ReplacedByTokenId { get; set; }

    public AuthUser User { get; set; } = null!;
}