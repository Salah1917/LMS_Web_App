namespace Lms.Modules.Auth.Entities;

/// <summary>
/// A hashed one-time code sent by email. Raw codes are never persisted.
/// </summary>
public sealed class OtpCode
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public string CodeHash { get; set; } = string.Empty;

    public string Purpose { get; set; } = OtpPurposes.EmailVerification;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset ExpiresAt { get; set; }

    public int AttemptCount { get; set; }

    public DateTimeOffset? ConsumedAt { get; set; }
}

/// <summary>
/// OTP purposes. Only email verification is used in this slice.
/// </summary>
public static class OtpPurposes
{
    public const string EmailVerification = "email_verification";
}