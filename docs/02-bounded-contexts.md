# 02. Bounded contexts (modules)

Status: accepted (commit 2). See ADR-0001 for why these are modules in one deployable.

## How the boundaries were chosen
Split by **business capability and data ownership**, not by technical layer. A module owns its
tables and its rules. If two modules keep needing each other's data, the boundary is wrong.

A key observation: **catalog data is read-heavy and changes rarely; seat availability is
write-heavy and highly contended.** They scale and fail differently, so they are separate modules.

## The modules
| Module | Owns (its data) | Responsibility | Does NOT do |
|---|---|---|---|
| **Identity** | Users, credentials, refresh tokens, roles | Authentication, token issuing | Business authorization rules of other modules |
| **Catalog** | Venues, seat maps, events, price tiers | Define what can be sold; publish events | Track who holds or bought a seat |
| **Booking** | Seat inventory per event (available/held/sold), holds, orders, tickets | The contended core: hold, checkout, expire, confirm, cancel | Charge money; send messages |
| **Payment** | Payment attempts, gateway references, idempotency records for payments | Talk to the gateway; report the outcome | Decide order state |
| **Notification** | Delivery log, templates | Send confirmations/alerts | Any business decision |

Shared kernel (`src/Shared`): Result type, domain base types, dispatcher, event bus abstraction.
It contains **no business concepts**. The moment it holds one, it becomes a hidden coupling point.

## Dependencies
```mermaid
flowchart LR
    Web[Angular app] --> Host
    subgraph Host[Host: one deployable]
        Identity
        Catalog
        Booking
        Payment
        Notification
    end
    Catalog -- EventPublished / EventCancelled --> Booking
    Booking -- PaymentRequested --> Payment
    Payment -- PaymentSucceeded / PaymentFailed --> Booking
    Booking -- OrderConfirmed / OrderCancelled --> Notification
    Payment -- PaymentFailed --> Notification
    Identity -. user id and roles in token claims .-> Catalog
    Identity -. user id and roles in token claims .-> Booking
```
Rules this diagram encodes:
- **Arrows are events or contracts, never table joins.** Booking does not query Catalog tables.
- **Identity is consumed through token claims**, not by calling the Identity module on every request.
- **Booking keeps its own copy** of what it needs from Catalog (seat ids, tier prices) when `EventPublished` arrives. It can then sell even if Catalog is slow, and prices are snapshotted (invariant I3).
- **No cycles in the command direction:** Booking asks Payment; Payment answers by event.

## Public contracts (first draft, finalized per module)
Integration events (immutable, versioned, carry ids and facts, not entities):
- `EventPublished { eventId, venueId, startsAt, holdMinutes, seats: [{ seatId, label, tier, price, currency }] }`
- `EventCancelled { eventId, reason }`
- `PaymentRequested { orderId, paymentId, amount, currency, idempotencyKey }`
- `PaymentSucceeded { orderId, paymentId, gatewayRef }` / `PaymentFailed { orderId, paymentId, reason }`
- `OrderConfirmed { orderId, customerId, tickets: [...] }` / `OrderCancelled { orderId, reason }`

Each handler of these events must be **idempotent**: delivery can repeat once a real broker is in place.

## Where each tough problem lives
| Problem | Module | Detail |
|---|---|---|
| Double-selling a seat | Booking | One row per (event, seat); atomic conditional update (ADR-0002, commit 3) |
| Hold expiry | Booking | `ExpiresAt` checked on every read/write; sweeper only tidies |
| Duplicate payment | Payment + Booking | Idempotency keys at both ends |
| Gateway outage | Payment | Timeout, retry, circuit breaker; Booking is told `PaymentFailed` and releases seats |
| Lost or repeated messages | Shared + each module | Outbox, inbox/idempotent consumers (commit 31) |

## What will break these boundaries (watch for it)
- A query that joins `booking.*` to `catalog.*`. Instead, copy the data you need into Booking on the event.
- A helper in Shared that knows what a "seat" is. Move it into the owning module.
- Two modules writing the same table. The owner exposes a command, the other calls it.
We will add **architecture tests** (commit 4) that fail the build when a module references another's internals.
