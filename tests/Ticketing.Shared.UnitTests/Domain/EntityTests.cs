using Ticketing.Shared.Domain;

namespace Ticketing.Shared.UnitTests.Domain;

[TestFixture]
public sealed class EntityTests
{
    [Test]
    public void Equals_SameTypeAndSameId_AreEqualEvenIfOtherStateDiffers()
    {
        var id = new SeatId(Guid.NewGuid());
        var first = new Seat(id, "A1");
        var second = new Seat(id, "A2-renamed");

        first.Should().Be(second, "an entity is identified by who it is, not by its current attribute values");
        (first == second).Should().BeTrue();
        (first != second).Should().BeFalse();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Test]
    public void Equals_SameTypeDifferentId_AreNotEqual()
    {
        var first = new Seat(SeatId.New(), "A1");
        var second = new Seat(SeatId.New(), "A1");

        first.Should().NotBe(second);
        (first == second).Should().BeFalse();
        (first != second).Should().BeTrue();
    }

    [Test]
    public void Equals_DifferentTypesSharingTheSameRawId_AreNotEqual()
    {
        var raw = Guid.NewGuid();
        var seat = new Seat(new SeatId(raw), "A1");
        var ticket = new Ticket(new SeatId(raw));

        seat.Equals(ticket).Should().BeFalse("a Seat and a Ticket are different things even if ids collide");
    }

    [Test]
    public void Equals_Null_IsFalseAndOperatorsAreNullSafe()
    {
        var seat = new Seat(SeatId.New(), "A1");
        Seat? nothing = null;
        Seat? alsoNothing = null;

        seat.Equals(null).Should().BeFalse();
        (seat == nothing).Should().BeFalse();
        (nothing == alsoNothing).Should().BeTrue();
        (nothing != seat).Should().BeTrue();
    }

    [Test]
    public void Equals_SameReference_IsTrue()
    {
        var seat = new Seat(SeatId.New(), "A1");

        seat.Equals(seat).Should().BeTrue();
    }

    [Test]
    public void HashSet_TreatsTwoInstancesOfTheSameEntityAsOne()
    {
        var id = SeatId.New();

        var set = new HashSet<Seat> { new(id, "A1"), new(id, "A1") };

        set.Should().HaveCount(1);
    }

    [Test]
    public void Constructor_WithDefaultStructId_Throws()
    {
        var act = () => new Seat(default, "A1");

        act.Should().Throw<ArgumentException>().WithParameterName("id");
    }

    [Test]
    public void Constructor_WithEmptyGuidId_Throws()
    {
        var act = () => new GuidEntity(Guid.Empty);

        act.Should().Throw<ArgumentException>().WithParameterName("id");
    }

    [Test]
    public void Constructor_WithNullReferenceTypeId_Throws()
    {
        var act = () => new StringEntity(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("id");
    }

    // ---------- test fixtures ----------

    private readonly record struct SeatId(Guid Value)
    {
        public static SeatId New() => new(Guid.NewGuid());
    }

    private sealed class Seat(SeatId id, string label) : Entity<SeatId>(id)
    {
        public string Label { get; } = label;
    }

    private sealed class Ticket(SeatId id) : Entity<SeatId>(id);

    private sealed class GuidEntity(Guid id) : Entity<Guid>(id);

    private sealed class StringEntity(string id) : Entity<string>(id);
}
