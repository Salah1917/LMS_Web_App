using Lms.SharedKernel.Domain;

namespace Lms.SharedKernel.Tests;

public sealed class ValueObjectTests
{
    [Fact]
    public void Value_objects_with_same_components_are_equal()
    {
        var left = new TestPoint(1, 2);
        var right = new TestPoint(1, 2);

        Assert.Equal(left, right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }

    [Fact]
    public void Value_objects_with_different_components_are_not_equal()
    {
        Assert.NotEqual(new TestPoint(1, 2), new TestPoint(1, 3));
    }

    [Fact]
    public void Value_objects_support_equality_operators()
    {
        var left = new TestPoint(1, 2);
        var right = new TestPoint(1, 2);

        Assert.True(left == right);
        Assert.False(left != right);
    }

    [Fact]
    public void Null_is_not_equal_to_a_value_object()
    {
        Assert.False(new TestPoint(1, 2).Equals(null));
    }
}

internal sealed class TestPoint : ValueObject
{
    public TestPoint(int x, int y)
    {
        X = x;
        Y = y;
    }

    public int X { get; }

    public int Y { get; }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return X;
        yield return Y;
    }
}