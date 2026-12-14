# Roadmap

**Current position:** Commit 5 done (awaiting user commit; first CI run still to be observed on GitHub). Next: Commit 6.

Rules: one concept per commit; each builds and passes tests; the user commits.
Plans change: if a commit is too big we split it, and we add what we discover.

## Phase 0: Foundations (think before coding)
- [x] 1. `chore: init repo, CLAUDE.md, ROADMAP, .gitignore, .editorconfig`
  Why: conventions written down first make every later review about design, not style.
- [x] 2. `docs: requirements, bounded contexts, ADR-0001 (modular monolith)`
  Why: boundaries are the hardest thing to change later; decide them while it's free.
- [x] 3. `docs: domain model, seat/reservation state machines, ADR-0002 (DB and concurrency strategy)`
  Why: concurrency is a design problem, not a coding trick. Pick the strategy before the code.
- [x] 4. `build: solution layout, global.json, Directory.Build.props, analyzers, warnings-as-errors`
  Why: quality gates are cheapest on an empty codebase.
- [x] 5. `ci: GitHub Actions build and test pipeline`
  Why: if it isn't built and tested automatically, it isn't really tested.

## Phase 1: Shared building blocks
- [ ] 6. `feat(shared): Result<T>, Error types, Guard clauses`
  Why: a consistent failure model prevents exceptions-as-control-flow.
- [ ] 7. `feat(shared): domain base types (Entity, AggregateRoot, ValueObject, IDomainEvent)`
  Why: aggregates define consistency boundaries.
- [ ] 8. `feat(shared): command/query dispatcher with pipeline behaviors`
  Why: understand what a mediator really is, and get a place for cross-cutting concerns.
- [ ] 9. `feat(shared): validation behavior (FluentValidation)`
  Why: validate at the boundary, once, uniformly.
- [ ] 10. `feat(host): API host, global exception handling (ProblemDetails), correlation ID middleware`
  Why: no stack traces leak to clients; every failure is traceable.
- [ ] 11. `feat(host): Serilog structured logging, request logging`
  Why: logs are queried, not read. Structure them.
- [ ] 12. `build(infra): docker-compose with PostgreSQL, health checks`
  Why: reproducible dev environment, one command.

## Phase 2: Catalog module (first full vertical slice)
- [ ] 13. `feat(catalog): domain, Event and Venue aggregates with invariants, plus unit tests`
- [ ] 14. `feat(catalog): EF Core persistence, schema, migrations`
- [ ] 15. `feat(catalog): create and publish event (command, validator, endpoint)`
- [ ] 16. `feat(catalog): queries, paging, filtering, read-model projections`
- [ ] 17. `test(catalog): Testcontainers integration tests and API tests`
  Why (phase): one slice end to end exposes design flaws while they're cheap.

## Phase 3: Identity and security
- [ ] 18. `feat(identity): users, password hashing, JWT issue and refresh`
- [ ] 19. `feat(security): authorization policies, role checks, ownership checks`
- [ ] 20. `feat(security): rate limiting, CORS, security headers, input hardening`

## Phase 4: Booking, the concurrency core
- [ ] 21. `feat(booking): domain, SeatHold and Order aggregates, state machine, plus tests`
- [ ] 22. `feat(booking): hold seats with optimistic concurrency and a unique constraint`
- [ ] 23. `test(booking): parallel-request tests proving no double booking`
- [ ] 24. `feat(booking): idempotency keys for safe retries`
- [ ] 25. `feat(booking): hold expiry background service, safe for multiple instances`
- [ ] 26. `feat(booking): cancellation and confirmation flow`
  Why (phase): a race condition you can't reproduce in a test isn't fixed.

## Phase 5: Events and Payment
- [ ] 27. `feat(shared): domain events and in-process event bus`
- [ ] 28. `feat(payment): fake gateway, resilience with Polly (retry, timeout, circuit breaker)`
- [ ] 28b. (optional stretch) `feat(payment): Razorpay test-mode adapter behind IPaymentGateway`
- [ ] 29. `feat(booking): order saga, payment failure releases seats`
- [ ] 30. `feat(notification): ticket confirmation handler`
- [ ] 31. `feat(shared): transactional outbox and inbox (idempotent consumers)`

## Phase 6: RabbitMQ and Docker
- [ ] 32. `feat(messaging): RabbitMQ publisher/consumer, ack, retry, dead-letter queues`
- [ ] 33. `refactor: replace the in-process bus with the broker, keep the same contract`
- [ ] 34. `build: Dockerfiles (multi-stage), full docker-compose`
- [ ] 35. `refactor: split Payment and Notification into separate services`

## Phase 7: Observability and performance
- [ ] 36. `feat(obs): OpenTelemetry traces and metrics across services and the broker`
- [ ] 37. `feat(obs): dashboards, health endpoints, structured alerts`
- [ ] 38. `perf: Redis caching for catalog reads, plus k6 load test and findings`

## Phase 8: Frontend and finish
- [ ] 39. `feat(web): Angular scaffold, auth, API client, error handling`
- [ ] 40. `feat(web): event browse and seat selection`
- [ ] 41. `feat(web): checkout, hold countdown, real-time seat updates (SignalR)`
- [ ] 42. `test(web): component and e2e tests`
- [ ] 43. `docs: runbook, architecture overview, retrospective`
