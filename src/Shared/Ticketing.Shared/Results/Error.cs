namespace Ticketing.Shared.Results;

/// <summary>
/// A described, expected failure. Immutable and compared by value.
/// <para>
/// <b>Code</b> is a stable, machine-readable identifier ("Booking.SeatsUnavailable"): clients and tests branch on it,
/// so it must not change casually. <b>Description</b> is for humans and may be reworded.
/// Never put secrets or personal data in either: they are logged and returned to callers.
/// </para>
/// </summary>
public sealed record Error
{
    private Error(string code, string description, ErrorType type)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentNullException.ThrowIfNull(description);

        Code = code;
        Description = description;
        Type = type;
    }

    public string Code { get; }

    public string Description { get; }

    public ErrorType Type { get; }

    public static Error Failure(string code, string description) => new(code, description, ErrorType.Failure);

    public static Error Validation(string code, string description) => new(code, description, ErrorType.Validation);

    public static Error NotFound(string code, string description) => new(code, description, ErrorType.NotFound);

    public static Error Conflict(string code, string description) => new(code, description, ErrorType.Conflict);

    public static Error Unauthorized(string code, string description) => new(code, description, ErrorType.Unauthorized);

    public static Error Forbidden(string code, string description) => new(code, description, ErrorType.Forbidden);
}
