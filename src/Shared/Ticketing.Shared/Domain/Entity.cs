namespace Ticketing.Shared.Domain;

/// <summary>
/// An object defined by its IDENTITY, not its attributes: a seat stays the same seat when its status changes.
/// Two entities are equal when they are the same kind of thing with the same id.
/// <para>
/// Use a strongly typed id (e.g. <c>readonly record struct SeatId(Guid Value)</c>) so a <c>SeatId</c> can never be passed
/// where an <c>OrderId</c> is expected. The compiler then catches a whole class of mix-ups.
/// </para>
/// Not thread-safe: an entity belongs to one unit of work (one request) at a time. Never share instances across threads.
/// </summary>
/// <typeparam name="TId">The identifier type. Its default value is rejected: "no id yet" is not a valid identity.</typeparam>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : notnull
{
    protected Entity(TId id)
    {
        ArgumentNullException.ThrowIfNull(id);

        if (typeof(TId).IsValueType && EqualityComparer<TId>.Default.Equals(id, default!))
        {
            throw new ArgumentException("An entity needs a real identifier, not the default value.", nameof(id));
        }

        Id = id;
    }

    public TId Id { get; }

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) =>
        left is null ? right is null : left.Equals(right);

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !(left == right);

    public bool Equals(Entity<TId>? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        // Same id is not enough: a Seat and a Ticket may legitimately share a raw id value.
        return GetType() == other.GetType() && EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    public override bool Equals(object? obj) => Equals(obj as Entity<TId>);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}
