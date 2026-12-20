namespace Lms.SharedKernel.Correlation;

/// <summary>
/// Creates correlation identifiers. Default implementation produces GUIDs;
/// tests can substitute a deterministic factory.
/// </summary>
public interface ICorrelationIdFactory
{
    /// <summary>Creates a new correlation identifier.</summary>
    string Create();
}
