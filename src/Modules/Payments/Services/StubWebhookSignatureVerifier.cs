namespace Lms.Modules.Payments.Services;

/// <summary>
/// Default webhook signature verifier that accepts every signature. Intended
/// for testing; replace with a real Stripe signature verifier in production.
/// </summary>
public sealed class StubWebhookSignatureVerifier : IWebhookSignatureVerifier
{
    public bool Verify(string payload, string signature, string secret) => true;
}

/// <summary>In-memory idempotency store for processed webhook events.</summary>
public sealed class InMemoryWebhookEventStore : IWebhookEventStore
{
    private readonly HashSet<string> _processed = new(StringComparer.Ordinal);

    public Task<bool> IsProcessedAsync(string eventId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_processed.Contains(eventId));

    public Task MarkProcessedAsync(string eventId, string type, CancellationToken cancellationToken = default)
    {
        _processed.Add(eventId);
        return Task.CompletedTask;
    }
}
