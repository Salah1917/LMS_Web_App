namespace Lms.Modules.Auth.Domain;

/// <summary>
/// Account lifecycle. New registrations are <see cref="Pending"/> until their
/// email OTP is verified.
/// </summary>
public enum UserStatus
{
    Pending,
    Active,
    Suspended,
    Banned
}