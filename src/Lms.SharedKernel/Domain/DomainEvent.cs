namespace Lms.SharedKernel.Domain;

/// <summary>
/// Marker for something that happened in the domain and may be published after
/// the transaction commits.
/// </summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredOn { get; }
}

/// <summary>
/// Base implementation providing the occurrence timestamp.
/// </summary>
public abstract class DomainEvent : IDomainEvent
{
    protected DomainEvent(DateTimeOffset occurredOn)
    {
        OccurredOn = occurredOn;
    }

    public DateTimeOffset OccurredOn { get; }
}