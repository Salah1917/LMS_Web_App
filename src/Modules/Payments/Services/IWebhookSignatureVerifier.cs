namespace Lms.Modules.Payments.Services;

/// <summary>Verifies webhook signatures (e.g. Stripe webhook signatures).</summary>
public interface IWebhookSignatureVerifier
{
    bool Verify(string payload, string signature, string secret);
}

/// <summary>Idempotency store for processed webhook events.</summary>
public interface IWebhookEventStore
{
    Task<bool> IsProcessedAsync(string eventId, CancellationToken cancellationToken = default);
    Task MarkProcessedAsync(string eventId, string type, CancellationToken cancellationToken = default);
}

/// <summary>Configurable Payments policy and gateway defaults.</summary>
public sealed class PaymentsOptions
{
    public const string SectionName = "Payments";

    /// <summary>Platform fee percentage applied to instructor earnings (e.g. 20%).</summary>
    public decimal PlatformFeePercent { get; set; } = 20m;

    /// <summary>Past-due grace period in days before access is revoked.</summary>
    public int PastDueGraceDays { get; set; } = 3;

    /// <summary>Stripe webhook signing secret.</summary>
    public string WebhookSecret { get; set; } = string.Empty;

    /// <summary>Stripe secret key (used by the real gateway adapter).</summary>
    public string SecretKey { get; set; } = string.Empty;
}
