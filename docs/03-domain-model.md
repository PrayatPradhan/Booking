# 03. Domain model and state machines

Status: accepted (commit 3). Implements the invariants I1 to I6 from `01-requirements.md`.
The concurrency mechanism is justified in ADR-0002.

## 1. Aggregates per module
An **aggregate** is a consistency boundary: everything inside is changed together and always valid.
Keep aggregates small, reference other aggregates by id, never by object.

### Catalog
| Aggregate | Contains | Key rules |
|---|---|---|
| **Venue** | Name, city, address, `SeatMap` (sections, rows, seats) | Seat labels are unique within the venue; a seat map has at least one seat |
| **Event** | VenueId, OrganizerId, title, category, startsAt, `HoldMinutes`, price tiers (section to price), status | Must start in the future to publish; every section has a price; **once Published, seat map and tiers are immutable (I5)**; only the owning organizer or an admin may change it |

### Booking
| Aggregate / record | Contains | Key rules |
|---|---|---|
| **EventSeat** (inventory row, see note) | EventId, SeatId, label, tier, price snapshot, status, HoldId, HeldUntil | One row per (event, seat). Status changes only through the atomic operations in section 4 |
| **SeatHold** | Id, EventId, CustomerId, seat ids, `ExpiresAt`, status | 1 to 6 seats; all seats belong to one event; only the owner can release or check out; expiry is checked against `TimeProvider` |
| **Order** | Id, CustomerId, EventId, lines (seat, price snapshot), `Money` total, status, tickets | **Total equals the sum of lines (I3)**; tickets exist only when Confirmed and exactly one per line (I4); forward-only transitions (I6) |

> **Why `EventSeat` is not a normal aggregate.** A textbook design would load an `EventInventory`
> aggregate holding every seat. A 20,000-seat event would then be one consistency boundary, so every
> customer would contend with every other. Instead each seat is its own tiny record, and we change
> several of them with **one set-based, conditional SQL statement** (ADR-0002). Business rules
> (max 6 seats, event published, not started) are still checked in the domain *before* the statement;
> the statement enforces the one rule only the database can enforce under concurrency: availability.
> This is a deliberate, documented trade-off of purity for scalability.

### Payment
| Aggregate | Contains | Key rules |
|---|---|---|
| **Payment** | Id, OrderId, `Money`, status, gateway reference, idempotency key, attempts | At most one successful payment per order; a **timeout is not a failure** (see state machine) |

### Notification and Identity
- **Notification:** `NotificationLog` (recipient, template, status, attempts). No business rules.
- **Identity:** `User` (email, password hash, roles, status) and `RefreshToken` (hashed, expiry, revoked).

## 2. Value objects (immutable, validated on creation, compared by value)
`Money(amount, currency)` (INR only for now; amount is `decimal`, never negative, no arithmetic across currencies),
`EmailAddress`, `SeatRef(section, row, number)`, `TicketNumber`, `IdempotencyKey`, strongly typed ids
(`EventId`, `OrderId`, ...) so a `SeatId` can never be passed where an `OrderId` is expected.

## 3. State machines
Rule: **a state change is a method on the aggregate that checks the current state.** There is no public setter on `Status`.

### 3.1 EventSeat (inventory)
```mermaid
stateDiagram-v2
    [*] --> Available: event published
    Available --> Held: hold (atomic)
    Held --> Available: release / expire / payment failed
    Held --> Sold: payment succeeded
    Sold --> Available: confirmed order cancelled (before cutoff)
    Sold --> [*]: event over
```
A seat is **effectively available** when `Status = Available` OR (`Status = Held` AND `HeldUntil <= now`).
Expired holds are therefore sellable the instant they expire, with or without the sweeper.

### 3.2 SeatHold
```mermaid
stateDiagram-v2
    [*] --> Active: seats held
    Active --> CheckedOut: customer checks out
    Active --> Released: customer releases
    Active --> Expired: ExpiresAt passed
    CheckedOut --> [*]
    Released --> [*]
    Expired --> [*]
```

### 3.3 Order
```mermaid
stateDiagram-v2
    [*] --> PendingPayment: checkout
    PendingPayment --> Confirmed: PaymentSucceeded and seats still ours
    PendingPayment --> Failed: PaymentFailed / payment window passed
    PendingPayment --> Cancelled: customer abandons
    Confirmed --> Cancelled: cancelled (before cutoff) or event cancelled
    Failed --> [*]
    Cancelled --> [*]
```
Late-success edge case: if payment succeeds *after* the window but the seats were never reclaimed, we still confirm
(first writer wins). If they were reclaimed by someone else, the order is `Failed` with reason
`SeatsLost` and is flagged `RefundRequired` (refund execution is out of scope; the flag makes it visible).

### 3.4 Payment
```mermaid
stateDiagram-v2
    [*] --> Initiated
    Initiated --> Succeeded
    Initiated --> Declined
    Initiated --> Unknown: timeout / network error
    Unknown --> Succeeded: reconciled with gateway
    Unknown --> Failed: reconciled with gateway
    Declined --> [*]
    Succeeded --> [*]
    Failed --> [*]
```
A timeout does **not** mean "not charged". `Unknown` payments are reconciled by asking the gateway using the
same idempotency key. Never release seats or retry-charge blindly on a timeout.

### 3.5 Event (Catalog)
`Draft` to `Published` to `Cancelled`. `Completed` is derived from the start time, not stored.
Published events cannot go back to Draft.

## 4. Main flows
### 4.1 Hold seats (the contended operation)
```mermaid
sequenceDiagram
    participant C as Customer
    participant API
    participant App as HoldSeatsHandler
    participant DB as PostgreSQL
    C->>API: POST /events/{id}/holds {seatIds} + Idempotency-Key
    API->>App: command (validated: 1 to 6 seats, authenticated)
    App->>App: domain checks: event published, not started, seat count
    App->>DB: BEGIN
    App->>DB: UPDATE event_seats SET Held ... WHERE ids and effectively available (SKIP LOCKED)
    DB-->>App: rows affected
    alt rows affected = requested
        App->>DB: INSERT seat_hold (+ idempotency record)
        App->>DB: COMMIT
        App-->>C: 201 hold, expiresAt
    else fewer
        App->>DB: ROLLBACK
        App-->>C: 409 SeatsUnavailable (which ones)
    end
```
All-or-nothing: either every seat is held or none is. Nothing waits on a lock, so a flash sale cannot pile up blocked connections.

### 4.2 Checkout, pay, confirm
1. **Checkout:** in one transaction, hold `Active` to `CheckedOut` (conditional on `ExpiresAt > now`),
   create `Order(PendingPayment)` with price snapshots, and **extend `HeldUntil` by the payment window** (default 5 min)
   so an in-flight payment cannot lose its seats to the sweeper or clock skew. Raise `PaymentRequested`.
2. **Payment** calls the gateway (idempotency key = payment id) and raises `PaymentSucceeded` or `PaymentFailed`.
3. **On success:** one transaction: `UPDATE event_seats SET Sold WHERE HoldId = @h AND Status = 'Held'`; if all rows
   updated, Order to `Confirmed`, insert tickets, raise `OrderConfirmed`; otherwise Order to `Failed(SeatsLost)`.
4. **On failure/expiry:** seats back to `Available`, Order to `Failed`.

## 5. Invariants: where each one is enforced (defense in depth)
| Invariant | Enforced by | Backstop |
|---|---|---|
| I1 Seat sold at most once | Atomic conditional UPDATE on the seat row | Unique index on `tickets (event_id, seat_id)` so even a code bug cannot issue two tickets |
| I2 One holder at a time | Same conditional UPDATE (`HoldId` set only if effectively available) | `CHECK` constraint: `Held` rows must have `HoldId` and `HeldUntil` |
| I3 Total equals the sum of lines | `Order` aggregate computes it; no setter | Test property: total always equals the sum |
| I4 One ticket per seat in a confirmed order | `Order.Confirm()` generates them | Unique index above |
| I5 Published seat map immutable | `Event` aggregate guards | Catalog module exposes no write path for the map once published |
| I6 Forward-only states | Aggregate methods check the current state | `CHECK` constraints on status values; tests for every illegal transition |

## 6. Tests this model dictates (written in phases 2 and 4)
- Every legal transition succeeds; **every illegal transition is rejected** (table-driven, per state machine).
- Hold of 7 seats rejected; hold on a started or unpublished event rejected; a duplicate seat id in one request rejected.
- N parallel holds on the same seat: exactly one wins, N-1 get `SeatsUnavailable`.
- Parallel holds on overlapping seat sets: no deadlock, no partial hold, no lost seat.
- A hold past `ExpiresAt` frees the seat for others *without* the sweeper running (`FakeTimeProvider`).
- Replayed request with the same idempotency key returns the original response and creates no second hold.
- Payment success after reclaim fails safe (`SeatsLost`, `RefundRequired`), never double-sells.
