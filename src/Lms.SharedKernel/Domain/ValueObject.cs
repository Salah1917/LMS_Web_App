namespace Lms.SharedKernel.Domain;

/// <summary>
/// Base class for value objects. Equality is structural, based on the components
/// returned by <see cref="GetEqualityComponents"/>.
/// </summary>
public abstract class ValueObject
{
    protected abstract IEnumerable<object> GetEqualityComponents();

    public override bool Equals(object? obj)
    {
        if (obj is not ValueObject other)
        {
            return false;
        }

        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        var left = GetEqualityComponents().GetEnumerator();
        var right = other.GetEqualityComponents().GetEnumerator();

        while (left.MoveNext() && right.MoveNext())
        {
            if (!EqualityComparer<object>.Default.Equals(left.Current, right.Current))
            {
                return false;
            }
        }

        return !left.MoveNext() && !right.MoveNext();
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();

        foreach (var component in GetEqualityComponents())
        {
            hash.Add(component);
        }

        return hash.ToHashCode();
    }

    public static bool operator ==(ValueObject? left, ValueObject? right)
    {
        if (left is null)
        {
            return right is null;
        }

        return left.Equals(right);
    }

    public static bool operator !=(ValueObject? left, ValueObject? right) => !(left == right);
}