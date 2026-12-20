namespace Lms.SharedKernel.Domain;

/// <summary>
/// Base class for identity-bearing domain objects. Equality is identity-based:
/// the same runtime type and identifier compare equal.
/// </summary>
public abstract class Entity<TId> where TId : notnull
{
    protected Entity()
    {
    }

    protected Entity(TId id)
    {
        Id = id;
    }

    public TId Id { get; protected set; } = default!;

    public override bool Equals(object? obj)
    {
        if (obj is null)
        {
            return false;
        }

        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        if (obj.GetType() != GetType())
        {
            return false;
        }

        if (obj is not Entity<TId> other)
        {
            return false;
        }

        return EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public override string ToString() => $"{GetType().Name}({Id})";
}