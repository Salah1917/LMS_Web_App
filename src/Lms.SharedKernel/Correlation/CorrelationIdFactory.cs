namespace Lms.SharedKernel.Correlation;

/// <summary>
/// Default correlation id factory producing GUID-based identifiers.
/// </summary>
public sealed class CorrelationIdFactory : ICorrelationIdFactory
{
    /// <inheritdoc />
    public string Create() => Guid.NewGuid().ToString("N");
}
