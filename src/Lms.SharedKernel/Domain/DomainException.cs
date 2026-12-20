namespace Lms.SharedKernel.Domain;

/// <summary>
/// Thrown when a domain rule is violated. Map to 422/409 at the API boundary.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }

    public DomainException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}