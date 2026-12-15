namespace Ticketing.Shared.Results;

/// <summary>
/// The CATEGORY of a failure. Categories describe what went wrong in business terms; they deliberately know
/// nothing about HTTP. The Host maps them to status codes (commit 10), so this kernel stays transport-agnostic.
/// </summary>
public enum ErrorType
{
    /// <summary>Unexpected-but-handled failure (something we could not do).</summary>
    Failure = 0,

    /// <summary>The request is invalid (bad input, rule violated by the caller).</summary>
    Validation = 1,

    /// <summary>The thing asked for does not exist (or the caller may not know that it does).</summary>
    NotFound = 2,

    /// <summary>The request conflicts with current state (seat already taken, duplicate, stale version).</summary>
    Conflict = 3,

    /// <summary>The caller is not authenticated.</summary>
    Unauthorized = 4,

    /// <summary>The caller is authenticated but not allowed.</summary>
    Forbidden = 5,
}
