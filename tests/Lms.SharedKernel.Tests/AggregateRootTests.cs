using Lms.SharedKernel.Domain;

namespace Lms.SharedKernel.Tests;

public sealed class AggregateRootTests
{
    [Fact]
    public void Raised_domain_events_are_exposed_until_cleared()
    {
        var aggregate = new TestAggregate(Guid.NewGuid());
        var occurredOn = DateTimeOffset.UtcNow;

        aggregate.RaiseForTest(new TestDomainEvent(occurredOn));

        var single = Assert.Single(aggregate.DomainEvents);
        Assert.IsType<TestDomainEvent>(single);
        Assert.Equal(occurredOn, single.OccurredOn);

        aggregate.ClearDomainEvents();

        Assert.Empty(aggregate.DomainEvents);
    }

    [Fact]
    public void RaiseDomainEvent_rejects_null()
    {
        var aggregate = new TestAggregate(Guid.NewGuid());

        Assert.Throws<ArgumentNullException>(() => aggregate.RaiseForTest(null!));
    }
}

internal sealed class TestAggregate : AggregateRoot<Guid>
{
    public TestAggregate(Guid id)
        : base(id)
    {
    }

    public void RaiseForTest(IDomainEvent domainEvent) => RaiseDomainEvent(domainEvent);
}

internal sealed class TestDomainEvent(DateTimeOffset occurredOn)
    : DomainEvent(occurredOn);