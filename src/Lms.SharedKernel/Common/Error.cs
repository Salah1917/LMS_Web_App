namespace Lms.SharedKernel.Common;

/// <summary>
/// A stable, machine-readable error descriptor returned to clients.
/// </summary>
public sealed record Error(string Code, string Description, ErrorType Type = ErrorType.Failure);

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden,
    Failure
}