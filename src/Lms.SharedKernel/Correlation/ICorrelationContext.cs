namespace Lms.SharedKernel.Correlation;

/// <summary>
/// Ambient correlation identifier for the current logical operation.
/// Populated from <c>X-Request-Id</c> request headers and propagated through
/// structured logs so a single request can be traced across modules.
/// </summary>
public interface ICorrelationContext
{
    /// <summary>The correlation id for the current logical operation, or null if none is set.</summary>
    string? CorrelationId { get; }

    /// <summary>Sets the correlation id for the current async-local scope.</summary>
    void SetCorrelationId(string correlationId);

    /// <summary>Clears the correlation id for the current async-local scope.</summary>
    void Clear();
}
