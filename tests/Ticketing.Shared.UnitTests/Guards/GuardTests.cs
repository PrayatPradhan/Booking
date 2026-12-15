using Ticketing.Shared.Guards;

namespace Ticketing.Shared.UnitTests.Guards;

[TestFixture]
public sealed class GuardTests
{
    // ---------- NotDefault ----------

    [Test]
    public void NotDefault_WithNonDefaultValue_ReturnsIt()
    {
        var id = Guid.NewGuid();

        Guard.NotDefault(id).Should().Be(id);
    }

    [Test]
    public void NotDefault_WithEmptyGuid_ThrowsNamingTheArgument()
    {
        var customerId = Guid.Empty;

        var act = () => Guard.NotDefault(customerId);

        act.Should().Throw<ArgumentException>().WithParameterName("customerId");
    }

    [Test]
    public void NotDefault_WithDefaultDateTimeOffset_Throws()
    {
        var startsAt = default(DateTimeOffset);

        var act = () => Guard.NotDefault(startsAt);

        act.Should().Throw<ArgumentException>().WithParameterName("startsAt");
    }

    // ---------- NotEmpty ----------

    [Test]
    public void NotEmpty_WithItems_ReturnsTheSameCollection()
    {
        IReadOnlyCollection<int> seats = [1, 2, 3];

        Guard.NotEmpty(seats).Should().BeSameAs(seats);
    }

    [Test]
    public void NotEmpty_WithEmptyCollection_ThrowsNamingTheArgument()
    {
        IReadOnlyCollection<int> seats = [];

        var act = () => Guard.NotEmpty(seats);

        act.Should().Throw<ArgumentException>().WithParameterName("seats");
    }

    [Test]
    public void NotEmpty_WithNull_ThrowsArgumentNullException()
    {
        IReadOnlyCollection<int>? seats = null;

        var act = () => Guard.NotEmpty(seats);

        act.Should().Throw<ArgumentNullException>().WithParameterName("seats");
    }
}
