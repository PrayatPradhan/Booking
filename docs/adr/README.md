# Architecture Decision Records

One short file per significant decision. Number sequentially, never delete: supersede instead.
Copy `0000-template.md` to start a new one.

| ADR | Title | Status |
|---|---|---|
| [0001](0001-modular-monolith.md) | Start as a modular monolith | Accepted |
| [0002](0002-persistence-and-seat-concurrency.md) | PostgreSQL, schema per module, atomic conditional updates for seats | Accepted |
| [0003](0003-build-quality-gates-and-test-stack.md) | Build quality gates and pinned test stack | Accepted |
| [0004](0004-value-objects-are-records.md) | Value objects are sealed records; no ValueObject base class | Accepted |
