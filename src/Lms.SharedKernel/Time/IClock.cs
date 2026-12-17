namespace Lms.SharedKernel.Time;

/// <summary>
/// Abstraction over the system clock so domain/application behavior is testable.
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}