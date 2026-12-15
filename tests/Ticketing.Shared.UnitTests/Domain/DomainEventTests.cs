using Ticketing.Shared.Domain;

namespace Ticketing.Shared.UnitTests.Domain;

[TestFixture]
public sealed class DomainEventTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 15, 10, 30, 0, TimeSpan.Zero);

    [Test]
    public void Constructor_RecordsWhenItHappened()
    {
        var domainEvent = new SomethingHappened(_now);

        domainEvent.OccurredOnUtc.Should().Be(_now);
    }

    [Test]
    public void Constructor_AssignsATimeOrderedUniqueId()
    {
        var first = new SomethingHappened(_now);
        var second = new SomethingHappened(_now);

        first.Id.Should().NotBe(Guid.Empty);
        first.Id.Version.Should().Be(7, "version-7 GUIDs sort by time, which keeps database indexes friendly");
        first.Id.Should().NotBe(second.Id);
    }

    [Test]
    public void Constructor_WithNonUtcTime_Throws()
    {
        var local = new DateTimeOffset(2026, 12, 15, 16, 0, 0, TimeSpan.FromHours(5.5));

        var act = () => new SomethingHappened(local);

        act.Should().Throw<ArgumentException>().WithParameterName("occurredOnUtc");
    }

    [Test]
    public void ImplementsTheDomainEventContract()
    {
        IDomainEvent domainEvent = new SomethingHappened(_now);

        domainEvent.Id.Should().NotBe(Guid.Empty);
        domainEvent.OccurredOnUtc.Should().Be(_now);
    }

    private sealed record SomethingHappened(DateTimeOffset When) : DomainEvent(When);
}
