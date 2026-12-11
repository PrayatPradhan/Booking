# ADR-0002: PostgreSQL, schema per module, and atomic conditional updates for seat inventory

- **Status:** Accepted
- **Date:** 2026-12-11

## Context
Requirement I1: a seat is never sold twice, under any concurrency, across multiple app instances.
Holds of up to 6 seats must be all-or-nothing. Flash sales concentrate many users on few rows.
We need relational integrity, transactions, constraints, and a free, widely-used database.
The truth about who owns a seat must live in **one place that every instance agrees on**: the database.

## Decision
1. **Database:** PostgreSQL. One database, **one schema per module** (`catalog`, `booking`, `payment`, `identity`, `notification`);
   modules never read each other's schemas. EF Core for ordinary aggregates; **hand-written SQL via EF/Dapper-style
   calls for the seat-inventory hot path.**
2. **Seat claiming:** a **single set-based conditional UPDATE** per hold, inside a transaction:
   it claims only rows that are *effectively available* (`Available`, or `Held` with `HeldUntil <= now`), selecting candidate rows
   with `FOR UPDATE SKIP LOCKED`. The number of rows affected must equal the number requested; otherwise roll back and
   return `SeatsUnavailable`. Nothing ever waits on a row lock.
3. **Defense in depth:** unique index on tickets `(event_id, seat_id)`; `CHECK` constraints on status/hold consistency.
4. **Other aggregates (Order, Payment, Event):** optimistic concurrency with PostgreSQL's `xmin` as the version token;
   a conflict surfaces as a typed error and the caller retries or reports.
5. **Time:** decisions use `TimeProvider` supplied by the app and passed to SQL as a parameter (testable). Hold extension
   at checkout absorbs small clock skew between instances.
6. **Idempotency:** a table keyed by (user, endpoint, key) storing a request fingerprint and the stored response.

## Alternatives considered
| Option | Pros | Cons | Why not |
|---|---|---|---|
| Optimistic concurrency (version token) on seat rows | Simple, no locks | Under contention most attempts fail and retry; multi-seat holds need several version checks; thundering herd in a flash sale | Fine for low-contention aggregates (we use it there), poor for the hot path |
| Pessimistic `SELECT ... FOR UPDATE` (blocking) | Easy to reason about | Waiters hold connections, so the pool exhausts under load; lock-order mistakes cause deadlocks | Fails the "no concurrency risks / no resource exhaustion" goal |
| `SERIALIZABLE` isolation | Correct by construction | Aborts and retries are heavy and unpredictable; hard to bound latency | Cost and unpredictability under flash-sale load |
| Distributed lock (Redis lock per seat or event) | Familiar pattern | Extra infrastructure and failure mode; lease can expire during a pause and two holders proceed; the database is still the truth, so the lock adds risk without removing the need for DB checks | Unnecessary; the DB can do this atomically |
| Serialize per event through a single consumer/actor | Zero contention logic, perfectly ordered | Throughput bounded per event; needs a broker/actor runtime; more moving parts | Keep as the escape hatch if one event overwhelms a single table (see below) |
| **Atomic conditional UPDATE with `SKIP LOCKED`** | **No waiting, no deadlocks, all-or-nothing, one round trip, works across any number of instances** | SQL is hand-written; rules split between domain (policy) and SQL (availability); `SKIP LOCKED` reports a lock-contended seat as unavailable (acceptable: someone is taking it right now) | Chosen |

## Consequences
- **Good:** correctness does not depend on app-level locking or on a sweeper; scales horizontally; failure mode is a clean
  409 the UI can handle ("pick other seats"); resource use is bounded because nothing blocks.
- **Bad:** the inventory path is not "pure DDD" and needs focused tests; hand-written SQL must be reviewed with care;
  `SKIP LOCKED` is Postgres-specific (we accept this lock-in; the port in Application hides it from callers).
- **Risks and how we test them:** parallel-hold tests with real PostgreSQL (Testcontainers) including overlapping seat sets;
  idempotency replay tests; time-travel tests with `FakeTimeProvider`.
- **Revisit when:** a single event's seat table becomes a measured bottleneck (add per-event partitioning or the
  single-consumer-per-event approach), or if we leave PostgreSQL.
