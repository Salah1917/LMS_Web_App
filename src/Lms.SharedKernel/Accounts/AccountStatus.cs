namespace Lms.SharedKernel.Accounts;

/// <summary>
/// Moderation status owned by the Users module. It is mirrored into Auth so
/// banned/suspended accounts cannot obtain new sessions.
/// </summary>
public enum AccountStatus
{
    Active,
    Suspended,
    Banned
}