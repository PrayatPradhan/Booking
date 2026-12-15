namespace Ticketing.Shared.Domain;

/// <summary>
/// Something meaningful that HAPPENED inside a module, named in the past tense ("SeatsHeld", "OrderConfirmed").
/// <para>
/// A domain event stays inside its module (in-process). An <b>integration event</b> is a different thing: a versioned
/// public contract in a module's <c>*.Contracts</c> project that crosses module or process boundaries.
/// A handler translates one into the other, so internal refactoring never breaks other modules.
/// </para>
/// </summary>
public interface IDomainEvent
{
    /// <summary>Unique id of this occurrence; lets consumers de-duplicate (idempotency).</summary>
    Guid Id { get; }

    /// <summary>When it happened, always in UTC.</summary>
    DateTimeOffset OccurredOnUtc { get; }
}
