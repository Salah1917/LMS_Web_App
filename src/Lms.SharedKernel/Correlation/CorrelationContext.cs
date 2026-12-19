using System.Threading;

namespace Lms.SharedKernel.Correlation;

/// <summary>
/// Async-local scoped correlation context. Safe to inject as a singleton
/// because storage is per-logical-call-context.
/// </summary>
public sealed class CorrelationContext : ICorrelationContext
{
    private static readonly AsyncLocal<string?> _correlationId = new();

    /// <inheritdoc />
    public string? CorrelationId => _correlationId.Value;

    /// <inheritdoc />
    public void SetCorrelationId(string correlationId)
    {
        _correlationId.Value = correlationId;
    }

    /// <inheritdoc />
    public void Clear()
    {
        _correlationId.Value = null;
    }
}
