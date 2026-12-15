namespace Ticketing.Shared.Domain;

/// <summary>
/// Base record for domain events. Time is supplied by the caller (the application layer owns the clock via
/// <see cref="TimeProvider"/>), so the domain stays pure and tests stay deterministic.
/// </summary>
public abstract record DomainEvent : IDomainEvent
{
    protected DomainEvent(DateTimeOffset occurredOnUtc)
    {
        if (occurredOnUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("The time must be in UTC (offset zero).", nameof(occurredOnUtc));
        }

        OccurredOnUtc = occurredOnUtc;

        // Version 7: the leading bits are the timestamp, so ids sort by time (index-friendly) yet stay globally unique.
        Id = Guid.CreateVersion7(occurredOnUtc);
    }

    public Guid Id { get; }

    public DateTimeOffset OccurredOnUtc { get; }
}
