namespace Ticketing.Shared.Domain;

/// <summary>
/// The single entry point of a consistency boundary. Everything inside an aggregate is changed together and is always valid;
/// outside code may only reference it by id and may only change it through methods on the root.
/// <para>
/// The root also remembers the <see cref="IDomainEvent"/>s its state changes produced. They are collected here and
/// published by infrastructure after a successful save (commit 27/31), never from inside the domain.
/// </para>
/// </summary>
/// <typeparam name="TId">The identifier type of the root.</typeparam>
public abstract class AggregateRoot<TId> : Entity<TId>
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AggregateRoot(TId id)
        : base(id)
    {
    }

    /// <summary>Events raised since the last <see cref="PullDomainEvents"/>, oldest first. A read-only view.</summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Hands the pending events to the caller AND clears them in one step. A separate "get, then clear" pair invites
    /// forgetting the clear and publishing twice; this makes the safe way the only way.
    /// </summary>
    public IReadOnlyList<IDomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToArray();
        _domainEvents.Clear();
        return events;
    }

    /// <summary>Records that something happened. Called by the aggregate's own methods after the state change is valid.</summary>
    protected void Raise(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }
}
