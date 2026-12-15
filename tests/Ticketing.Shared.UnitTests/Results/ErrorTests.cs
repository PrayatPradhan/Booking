using Ticketing.Shared.Results;

namespace Ticketing.Shared.UnitTests.Results;

[TestFixture]
public sealed class ErrorTests
{
    [TestCase(ErrorType.Failure)]
    [TestCase(ErrorType.Validation)]
    [TestCase(ErrorType.NotFound)]
    [TestCase(ErrorType.Conflict)]
    [TestCase(ErrorType.Unauthorized)]
    [TestCase(ErrorType.Forbidden)]
    public void Factory_ForEachType_CreatesErrorWithMatchingType(ErrorType type)
    {
        var error = type switch
        {
            ErrorType.Failure => Error.Failure("Code", "Description"),
            ErrorType.Validation => Error.Validation("Code", "Description"),
            ErrorType.NotFound => Error.NotFound("Code", "Description"),
            ErrorType.Conflict => Error.Conflict("Code", "Description"),
            ErrorType.Unauthorized => Error.Unauthorized("Code", "Description"),
            ErrorType.Forbidden => Error.Forbidden("Code", "Description"),
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };

        error.Type.Should().Be(type);
        error.Code.Should().Be("Code");
        error.Description.Should().Be("Description");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Factory_WithBlankCode_Throws(string? code)
    {
        var act = () => Error.NotFound(code!, "Description");

        act.Should().Throw<ArgumentException>();
    }

    [Test]
    public void Factory_WithNullDescription_Throws()
    {
        var act = () => Error.NotFound("Code", null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void Equality_ErrorsWithSameValues_AreEqual()
    {
        var first = Error.NotFound("Event.NotFound", "Event not found.");
        var second = Error.NotFound("Event.NotFound", "Event not found.");

        first.Should().Be(second);
        (first == second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Test]
    public void Equality_SameCodeButDifferentType_AreNotEqual()
    {
        var notFound = Error.NotFound("Same.Code", "Description");
        var conflict = Error.Conflict("Same.Code", "Description");

        notFound.Should().NotBe(conflict);
    }
}
