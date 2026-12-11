# 01. Requirements

Status: accepted (commit 2). Change via a new commit and, if it alters a decision, an ADR.

## 1. Product decisions
| # | Decision | Value | Reason |
|---|---|---|---|
| D1 | Seating model | **Reserved seating** (a specific seat per ticket) | Hardest concurrency problem, best for learning |
| D2 | Hold duration | **10 minutes**, configurable per event | Long enough to pay, short enough not to block inventory |
| D3 | Max seats per order | **6** | Limits abuse and hoarding |
| D4 | Currency | **INR only in the MVP**; amounts stored as `decimal` + ISO currency code | Single currency avoids FX; the code column keeps the door open |
| D5 | Payment | `IPaymentGateway` port; **fake adapter** now (success/decline/timeout), optional **Razorpay test-mode** adapter later | Deterministic tests; real gateway behind the same port; no card data on our servers |
| D6 | Roles | **Customer, Organizer, Admin** | See section 2 |
| D7 | Tickets | One ticket per seat, unique ticket number + QR payload; delivered via an email stub | Real email/QR rendering is a later nice-to-have |

## 2. Actors
- **Customer:** browses events, holds seats, pays, views and cancels own orders.
- **Organizer:** creates venues and events, publishes and cancels own events, sees sales for own events.
- **Admin:** manages users and can act on any event or order; can view audit logs.
- **System:** background jobs (hold expiry, outbox relay), payment gateway callbacks.

## 3. Functional requirements (user stories)
**Identity**
- US-01 Register and log in; receive a short-lived access token and a refresh token.
- US-02 Log out / revoke a refresh token.

**Catalog**
- US-10 (Organizer) Create a venue with a seat map (sections, rows, seats).
- US-11 (Organizer) Create an event for a venue with price tiers per section; publish it (immutable seat map once published).
- US-12 (Organizer) Cancel an event; this triggers order cancellation for affected customers.
- US-13 (Anyone) Browse and search published events (paged, filterable by date, city, category).
- US-14 (Anyone) View an event with per-seat availability.

**Booking**
- US-20 (Customer) Hold 1 to 6 specific seats for 10 minutes. Seats are all-or-nothing.
- US-21 (Customer) See the remaining hold time; release the hold early.
- US-22 (Customer) Checkout a hold: creates an order and a payment request.
- US-23 (System) Expire holds that pass their TTL; seats become available again.
- US-24 (Customer) Cancel a confirmed order before the event (policy: allowed until 24h before start; refund is out of scope, see non-goals).
- US-25 (Customer) View own orders and tickets.

**Payment**
- US-30 Pay for an order; outcome is success, decline or timeout.
- US-31 Payment success confirms the order and issues tickets; failure releases the seats.
- US-32 Retried or duplicated payment requests never charge twice.

**Notification**
- US-40 Customer receives a confirmation (email stub) with ticket numbers after a confirmed order.
- US-41 Customer is informed when payment fails or an event is cancelled.

## 4. Business invariants (must never be violated)
- I1 A seat is sold to **at most one** order for a given event. No exceptions, under any concurrency.
- I2 A seat is held by at most one customer at a time and only until the hold expires.
- I3 An order's total equals the sum of its seat prices at the time of checkout (prices are snapshotted).
- I4 A confirmed order always has exactly one ticket per seat.
- I5 A published event's seat map and tiers cannot change.
- I6 Holds, orders and payments only move forward through their defined state machines (see commit 3).

## 5. Non-functional requirements (measurable)
| Area | Requirement | How we prove it |
|---|---|---|
| Correctness | Zero double-sold seats under concurrent load (I1) | Parallel-request tests (commit 23), k6 load test (commit 38) |
| Latency | Hold-seats p95 under 300 ms and browse p95 under 150 ms at 500 concurrent users on one instance | k6 (commit 38) |
| Hold expiry | A seat is **never sellable** after its hold expires (checked at read/write time against `ExpiresAt`); the background sweeper only reclaims state within 30 s | Time-controlled tests via `TimeProvider` |
| Idempotency | Any retried mutating request carrying the same `Idempotency-Key` yields the same result and one side effect | Commit 24 tests |
| Availability | Design target 99.9%; graceful degradation: browsing keeps working if Payment or Notification is down | Resilience tests (commits 28, 35) |
| Resource safety | No leaked connections, handles or unbounded memory growth; every I/O call honors cancellation and has a timeout | Code rules, load-test soak, analyzers |
| Security | OWASP ASVS L1 as a checklist; passwords hashed with a modern KDF; least-privilege authorization; rate limiting; no secrets in the repo | Commits 18 to 20, security review |
| Privacy | No PII or secrets in logs; personal data is minimal and deletable | Log review, tests |
| Observability | Every request has a correlation/trace ID returned to the client; structured logs; traces span HTTP, DB and broker; key business metrics (holds, conversions, expiries, failed payments) | Commits 10, 11, 36, 37 |
| Testability | Domain logic at least 90% covered; every module has unit and integration tests; time and randomness are injected | CI coverage gate |
| Maintainability | Warnings are errors; modules depend only on each other's public contracts (enforced by architecture tests) | Commit 4 and architecture tests |
| Operability | One command starts the full stack locally; health/readiness endpoints; config via environment | Commits 12, 34 |

## 6. Non-goals (explicitly out of scope for the MVP)
- Refund processing (cancellation changes state; the money movement is not modeled).
- Multiple currencies, taxes, fees, promo codes, dynamic pricing.
- General-admission or standing zones; seat-map visual editor; seat transfers or resale.
- Waiting lists and queues for hot events (a strong follow-up exercise).
- Real PCI-scope card handling; we never see card numbers.
- Multi-region deployment, Kubernetes.

## 7. Assumptions and risks
- Single PostgreSQL primary; we scale reads with caching first (commit 38).
- Flash sales concentrate load on few rows; this is the main performance risk and is addressed by row-level conflict design (ADR-0002).
- The clock is trusted within a few seconds; holds use server time only.
