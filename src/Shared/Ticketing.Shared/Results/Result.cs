using System.Diagnostics.CodeAnalysis;

namespace Ticketing.Shared.Results;

/// <summary>
/// The outcome of an operation that can fail in an EXPECTED way and returns nothing on success.
/// <para>
/// Rule of the codebase: expected failures (not found, conflict, invalid input) are returned as a <see cref="Result"/>;
/// exceptions are reserved for bugs and infrastructure faults. The signature then tells the truth about what can happen.
/// </para>
/// A result is either a success or a failure carrying exactly one <see cref="Results.Error"/>;
/// the constructor makes any other combination impossible.
/// </summary>
public class Result
{
    private readonly Error? _error;

    protected Result(Error? error)
    {
        _error = error;
    }

    public bool IsSuccess => _error is null;

    public bool IsFailure => !IsSuccess;

    /// <summary>The failure. Reading it from a success is a programming error, so it throws.</summary>
    /// <exception cref="InvalidOperationException">The result is a success.</exception>
    public Error Error => _error ?? throw new InvalidOperationException("A successful result has no error. Check IsFailure first.");

    public static Result Success() => new(error: null);

    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }

    public static Result<TValue> Success<TValue>(TValue value) => Result<TValue>.Create(value);

    public static Result<TValue> Failure<TValue>(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return Result<TValue>.CreateFailure(error);
    }

    /// <summary>Collapses both outcomes into one value: the compiler forces you to handle each.</summary>
    public TOut Match<TOut>(Func<TOut> onSuccess, Func<Error, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        return _error is null ? onSuccess() : onFailure(_error);
    }
}

/// <summary>A <see cref="Result"/> that carries a value when it succeeds.</summary>
/// <typeparam name="T">The success value. Never null for a success.</typeparam>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, Error? error)
        : base(error)
    {
        _value = value;
    }

    /// <summary>The success value. Reading it from a failure is a programming error, so it throws
    /// (returning <c>default</c> would silently hide a missing failure check).</summary>
    /// <exception cref="InvalidOperationException">The result is a failure.</exception>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value. Check IsSuccess first.");

    [SuppressMessage("Usage", "CA2225:Operator overloads have named alternates",
        Justification = "Result.Success(value) is the named alternate; the operator only removes ceremony at return sites.")]
    public static implicit operator Result<T>(T value) => Create(value);

    [SuppressMessage("Usage", "CA2225:Operator overloads have named alternates",
        Justification = "Result.Failure<T>(error) is the named alternate; the operator only removes ceremony at return sites.")]
    public static implicit operator Result<T>(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return CreateFailure(error);
    }

    internal static Result<T> Create(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(value, error: null);
    }

    internal static Result<T> CreateFailure(Error error) => new(value: default, error);

    /// <summary>Transforms the value if successful; otherwise carries the same error forward untouched.</summary>
    public Result<TOut> Map<TOut>(Func<T, TOut> map)
    {
        ArgumentNullException.ThrowIfNull(map);

        return IsSuccess ? Result.Success(map(Value)) : Result.Failure<TOut>(Error);
    }

    /// <summary>Chains another operation that can itself fail. Stops at the first failure ("railway" style).</summary>
    public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);

        return IsSuccess ? bind(Value) : Result.Failure<TOut>(Error);
    }

    /// <summary>Collapses both outcomes into one value: the compiler forces you to handle each.</summary>
    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Error, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);

        return IsSuccess ? onSuccess(Value) : onFailure(Error);
    }
}
