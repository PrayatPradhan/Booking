using System.Runtime.CompilerServices;

namespace Ticketing.Shared.Guards;

/// <summary>
/// Guard clauses for PROGRAMMING errors: arguments that must never be wrong if the calling code is correct.
/// They throw. They are not for user input; bad user input is an expected failure and returns a <c>Result</c>.
/// <para>
/// Prefer the built-in helpers when they exist (<c>ArgumentNullException.ThrowIfNull</c>,
/// <c>ArgumentException.ThrowIfNullOrWhiteSpace</c>, <c>ArgumentOutOfRangeException.ThrowIfNegative</c>, ...).
/// This class only adds what the BCL lacks, so there is one obvious way to do each check.
/// </para>
/// </summary>
public static class Guard
{
    /// <summary>Rejects <c>default</c> for value types such as <see cref="Guid"/> (<c>Guid.Empty</c>) or <see cref="DateTimeOffset"/>.</summary>
    public static T NotDefault<T>(T value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
        where T : struct, IEquatable<T>
    {
        if (value.Equals(default))
        {
            throw new ArgumentException("The value must not be the default value.", paramName);
        }

        return value;
    }

    /// <summary>Rejects null and empty collections. Returns the collection so calls can be chained into assignments.</summary>
    public static IReadOnlyCollection<T> NotEmpty<T>(
        IReadOnlyCollection<T>? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        ArgumentNullException.ThrowIfNull(value, paramName);

        if (value.Count == 0)
        {
            throw new ArgumentException("The collection must contain at least one item.", paramName);
        }

        return value;
    }
}
