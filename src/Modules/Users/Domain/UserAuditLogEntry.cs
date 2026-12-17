using Lms.SharedKernel.Accounts;
using Lms.SharedKernel.Domain;

namespace Lms.Modules.Users.Domain;

public enum UserAuditAction
{
    StatusChanged
}

/// <summary>
/// Append-only audit record for administrative account actions. The Users
/// module owns this log; Auth never reads it.
/// </summary>
public sealed class UserAuditLogEntry : Entity<Guid>
{
    public const int MaxReasonLength = 1000;

    private UserAuditLogEntry()
    {
    }

    private UserAuditLogEntry(
        Guid id,
        Guid adminUserId,
        Guid targetUserId,
        UserAuditAction action,
        AccountStatus previousStatus,
        AccountStatus newStatus,
        string? reason,
        DateTimeOffset now)
        : base(id)
    {
        AdminUserId = adminUserId;
        TargetUserId = targetUserId;
        Action = action;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        Reason = reason;
        CreatedAt = now;
    }

    public Guid AdminUserId { get; private set; }

    public Guid TargetUserId { get; private set; }

    public UserAuditAction Action { get; private set; }

    public AccountStatus PreviousStatus { get; private set; }

    public AccountStatus NewStatus { get; private set; }

    public string? Reason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static UserAuditLogEntry Record(
        Guid adminUserId,
        Guid targetUserId,
        AccountStatus previousStatus,
        AccountStatus newStatus,
        string? reason,
        DateTimeOffset now) =>
        new(Guid.NewGuid(), adminUserId, targetUserId, UserAuditAction.StatusChanged, previousStatus, newStatus, reason, now);
}