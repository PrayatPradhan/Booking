using Ticketing.Shared.Results;

namespace Ticketing.Shared.UnitTests.Results;

[TestFixture]
public sealed class ResultTests
{
    private static readonly Error _notFound = Error.NotFound("Event.NotFound", "Event not found.");

    // ---------- Result (no value) ----------

    [Test]
    public void Success_IsSuccessWithoutError()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
    }

    [Test]
    public void Success_AccessingError_Throws()
    {
        var result = Result.Success();

        var act = () => result.Error;

        act.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public void Failure_IsFailureCarryingTheError()
    {
        var result = Result.Failure(_notFound);

        result.IsFailure.Should().BeTrue();
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(_notFound);
    }

    [Test]
    public void Failure_WithNullError_Throws()
    {
        var act = () => Result.Failure(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void Match_OnSuccess_RunsOnlySuccessBranch()
    {
        var output = Result.Success().Match(onSuccess: () => "ok", onFailure: _ => "failed");

        output.Should().Be("ok");
    }

    [Test]
    public void Match_OnFailure_RunsOnlyFailureBranchWithTheError()
    {
        var output = Result.Failure(_notFound).Match(onSuccess: () => "ok", onFailure: e => e.Code);

        output.Should().Be("Event.NotFound");
    }

    // ---------- Result<T> ----------

    [Test]
    public void SuccessWithValue_ExposesTheValue()
    {
        var result = Result.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Test]
    public void SuccessWithValue_WithNull_Throws()
    {
        var act = () => Result.Success<string>(null!);

        act.Should().Throw<ArgumentNullException>("a successful result must always carry a value");
    }

    [Test]
    public void FailureWithValueType_AccessingValue_ThrowsInsteadOfReturningDefault()
    {
        var result = Result.Failure<int>(_notFound);

        var act = () => result.Value;

        act.Should().Throw<InvalidOperationException>("silently returning default(T) would hide a missing failure check");
    }

    [Test]
    public void FailureWithValueType_CarriesTheError()
    {
        var result = Result.Failure<int>(_notFound);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(_notFound);
    }

    [Test]
    public void ImplicitConversion_FromValue_CreatesSuccess()
    {
        Result<string> result = "hello";

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("hello");
    }

    [Test]
    public void ImplicitConversion_FromError_CreatesFailure()
    {
        Result<string> result = _notFound;

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(_notFound);
    }

    [Test]
    public void Map_OnSuccess_TransformsTheValue()
    {
        var result = Result.Success(21).Map(x => x * 2);

        result.Value.Should().Be(42);
    }

    [Test]
    public void Map_OnFailure_PropagatesErrorWithoutCallingTheFunction()
    {
        var called = false;

        var result = Result.Failure<int>(_notFound).Map(x =>
        {
            called = true;
            return x * 2;
        });

        result.Error.Should().Be(_notFound);
        called.Should().BeFalse();
    }

    [Test]
    public void Bind_OnSuccess_ReturnsTheInnerResult()
    {
        var result = Result.Success(10).Bind(x => x > 5 ? Result.Success("big") : Result.Failure<string>(_notFound));

        result.Value.Should().Be("big");
    }

    [Test]
    public void Bind_WhenInnerFails_ReturnsTheInnerError()
    {
        var result = Result.Success(1).Bind(_ => Result.Failure<string>(_notFound));

        result.Error.Should().Be(_notFound);
    }

    [Test]
    public void Bind_OnFailure_PropagatesErrorWithoutCallingTheFunction()
    {
        var called = false;

        var result = Result.Failure<int>(_notFound).Bind(x =>
        {
            called = true;
            return Result.Success(x);
        });

        result.Error.Should().Be(_notFound);
        called.Should().BeFalse();
    }

    [Test]
    public void MatchWithValue_OnSuccess_RunsSuccessBranchWithValue()
    {
        var output = Result.Success(7).Match(onSuccess: v => $"value {v}", onFailure: e => e.Code);

        output.Should().Be("value 7");
    }

    [Test]
    public void MatchWithValue_OnFailure_RunsFailureBranch()
    {
        var output = Result.Failure<int>(_notFound).Match(onSuccess: v => $"value {v}", onFailure: e => e.Code);

        output.Should().Be("Event.NotFound");
    }

    [Test]
    public void ResultWithValue_IsAlsoAResult_SoGenericHelpersCanHandleBoth()
    {
        Result result = Result.Success(1);

        result.IsSuccess.Should().BeTrue();
    }
}
