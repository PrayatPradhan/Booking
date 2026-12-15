using Ticketing.Shared.Domain;

namespace Ticketing.Shared.UnitTests.Domain;

[TestFixture]
public sealed class AggregateRootTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 15, 10, 30, 0, TimeSpan.Zero);

    [Test]
    public void NewAggregate_HasNoDomainEvents()
    {
        var order = new Order(Guid.NewGuid());

        order.DomainEvents.Should().BeEmpty();
    }

    [Test]
    public void Raise_RecordsEventsInTheOrderTheyHappened()
    {
        var order = new Order(Guid.NewGuid());

        order.Place(_now);
        order.Confirm(_now.AddMinutes(1));

        order.DomainEvents.Select(e => e.GetType()).Should().Equal(typeof(OrderPlaced), typeof(OrderConfirmed));
    }

    [Test]
    public void Raise_WithNull_Throws()
    {
        var order = new Order(Guid.NewGuid());

        var act = () => order.RaiseNothing();

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void PullDomainEvents_ReturnsTheEventsAndClearsThem()
    {
        var order = new Order(Guid.NewGuid());
        order.Place(_now);

        var pulled = order.PullDomainEvents();

        pulled.Should().ContainSingle().Which.Should().BeOfType<OrderPlaced>();
        order.DomainEvents.Should().BeEmpty("pulling hands ownership to the caller so events cannot be dispatched twice");
    }

    [Test]
    public void PullDomainEvents_CalledTwice_SecondCallIsEmpty()
    {
        var order = new Order(Guid.NewGuid());
        order.Place(_now);
        order.PullDomainEvents();

        order.PullDomainEvents().Should().BeEmpty();
    }

    [Test]
    public void PullDomainEvents_ResultIsASnapshotUnaffectedByLaterEvents()
    {
        var order = new Order(Guid.NewGuid());
        order.Place(_now);
        var pulled = order.PullDomainEvents();

        order.Confirm(_now.AddMinutes(1));

        pulled.Should().ContainSingle();
    }

    [Test]
    public void DomainEvents_IsAReadOnlyViewThatCannotBeUsedToTamperWithTheAggregate()
    {
        var order = new Order(Guid.NewGuid());
        order.Place(_now);

        var view = (IList<IDomainEvent>)order.DomainEvents;
        var act = () => view.Clear();

        act.Should().Throw<NotSupportedException>();
        order.DomainEvents.Should().ContainSingle();
    }

    [Test]
    public void AggregateRoot_IsAnEntity_SoItIsComparedById()
    {
        var id = Guid.NewGuid();

        new Order(id).Should().Be(new Order(id));
    }

    // ---------- test fixtures ----------

    private sealed record OrderPlaced(DateTimeOffset When) : DomainEvent(When);

    private sealed record OrderConfirmed(DateTimeOffset When) : DomainEvent(When);

    private sealed class Order(Guid id) : AggregateRoot<Guid>(id)
    {
        public void Place(DateTimeOffset now) => Raise(new OrderPlaced(now));

        public void Confirm(DateTimeOffset now) => Raise(new OrderConfirmed(now));

        public void RaiseNothing() => Raise(null!);
    }
}
