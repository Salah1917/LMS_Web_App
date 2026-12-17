using Lms.SharedKernel.Domain;

namespace Lms.SharedKernel.Tests;

public sealed class EntityTests
{
    [Fact]
    public void Entities_with_same_type_and_id_are_equal()
    {
        var id = Guid.NewGuid();
        var left = new TestEntity(id);
        var right = new TestEntity(id);

        Assert.Equal(left, right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }

    [Fact]
    public void Entities_with_different_ids_are_not_equal()
    {
        Assert.NotEqual(new TestEntity(Guid.NewGuid()), new TestEntity(Guid.NewGuid()));
    }

    [Fact]
    public void Entities_with_different_types_are_not_equal_even_with_same_id()
    {
        var id = Guid.NewGuid();
        var left = new TestEntity(id);
        var right = new OtherEntity(id);

        Assert.False(left.Equals(right));
    }

    [Fact]
    public void Null_is_not_equal_to_an_entity()
    {
        Assert.False(new TestEntity(Guid.NewGuid()).Equals(null));
    }
}

internal sealed class TestEntity : Entity<Guid>
{
    public TestEntity(Guid id)
        : base(id)
    {
    }
}

internal sealed class OtherEntity : Entity<Guid>
{
    public OtherEntity(Guid id)
        : base(id)
    {
    }
}