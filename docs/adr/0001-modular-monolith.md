# ADR-0001: Start as a modular monolith

- **Status:** Accepted
- **Date:** 2026-12-11

## Context
We are building a ticketing platform with five capabilities (Identity, Catalog, Booking, Payment,
Notification). The goal is production-grade design and a learning path from mid to senior.
The team is one developer plus an assistant; there is no operational platform yet, and the
domain boundaries are still hypotheses. Booking has hard consistency needs (no double-selling).
Payment and Notification are naturally asynchronous and could be separate services later.

## Decision
We will build **one deployable application containing independent modules**, each with its own
Domain/Application/Infrastructure/Api projects and its own database schema. Modules communicate
only through public contracts and events behind `IEventBus` (in-process first, RabbitMQ in phase 6).
Module isolation is enforced by architecture tests, not by convention alone.
We will extract Payment and Notification into separate services in phase 6 only if the broker
integration shows the boundary holds.

## Alternatives considered
| Option | Pros | Cons | Why not |
|---|---|---|---|
| Classic layered monolith (Controllers/Services/Repos) | Simplest to start | Boundaries by technical layer; everything couples to everything; hard to split later | Teaches the wrong habit; creates a "big ball of mud" |
| Microservices from day one | Independent deploy/scale; realistic | Distributed transactions, versioning, deployment and debugging cost before any behavior exists; boundaries guessed too early | Cost far exceeds learning value at this stage; wrong boundaries are very expensive to move across services |
| Serverless / functions | Elastic, cheap at low load | Hard local dev and testing; cold starts; unnatural for long-lived workflows | Poor fit for stateful booking flow and for the learning goals |
| **Modular monolith** | **Real boundaries, one deploy, ACID inside a module, cheap refactoring of boundaries, a clean path to services** | Discipline needed; one scaling unit; a bad module can still exhaust shared resources | Chosen |

## Consequences
- **Good:** fast feedback and simple local development; boundaries can still move cheaply; the same
  code later becomes services because modules already talk through contracts; transactions stay local to a module.
- **Bad:** the whole app scales and deploys together; shared process means a runaway module can starve others
  (mitigate with timeouts, bulkheads, rate limits); isolation depends on tests and review staying strict.
- **Revisit when:** a module needs a different scaling profile (Booking under flash-sale load while Catalog is idle),
  a different release cadence, a different technology, or team ownership splits. Payment and Notification
  are the first candidates because they are asynchronous and failure-prone.
