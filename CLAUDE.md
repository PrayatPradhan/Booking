# Ticketing: project rules for Claude

Event ticket booking platform, built commit by commit as a teaching project
(mid-level to senior). Read `docs/ROADMAP.md` first: it holds the plan and the current position.

## Workflow (most important)
- Work ONE roadmap commit at a time. Do not start the next until the user says "go".
- Before writing a commit: explain what, why, what a mid-level dev would do instead, and what can go wrong.
- **The user makes the git commits. Never run `git add` / `git commit`.** Suggest a commit message instead.
- Every commit must build and pass all tests. Run them before saying "done".
- After each commit: tick it in `docs/ROADMAP.md` and update "Current position".
- Significant decisions get an ADR in `docs/adr/` (copy `0000-template.md`).
- After each commit, append the principle it taught to the log at the bottom of `docs/design-philosophy.md`
  (and add a section if it is a new idea). When explaining a design, use that doc's five questions and its junior-friendly tone.

## Stack
.NET 10 (pinned in `global.json`), ASP.NET Core Minimal APIs, EF Core + PostgreSQL,
RabbitMQ (later phase), Angular (web/), Docker Compose (deploy/).
Tests: NUnit 4.6.1 + FluentAssertions **7.2.2 pinned** (v8+ is commercial; do not upgrade) + NSubstitute + Testcontainers (ADR-0003).
Package versions live ONLY in `Directory.Packages.props` (central package management); csproj files never carry a `Version`.
No MediatR / MassTransit (commercial licenses): use our own small dispatcher and raw RabbitMQ.Client.

## Layout
```
src/<Module>/Ticketing.<Module>.{Domain,Application,Infrastructure,Api,Contracts}   per business module
      Contracts = integration events + public interfaces; the ONLY project other modules may reference
src/Shared/Ticketing.Shared/                                     cross-cutting building blocks (no business concepts)
src/Host/Ticketing.Host/                                         composition root (the only runnable API)
tests/Ticketing.<Module>.{UnitTests,IntegrationTests}, tests/Ticketing.Architecture.Tests
(assembly name == root namespace == project name. Every new src project must be referenced by Ticketing.Architecture.Tests.)
Solution file: `Ticketing.slnx` (new .NET 10 format). Add projects with `dotnet sln add <csproj> -s src|tests`.
web/        Angular app
deploy/     docker-compose, Dockerfiles
docs/       ROADMAP.md, adr/
```

## Architecture rules
- Modular monolith. Modules are independent: no references to another module's Domain/Infrastructure,
  only to its public contracts. No cross-module DB joins; each module owns its schema.
- Dependencies point inward: Domain <- Application <- Infrastructure/Api. Domain has no package dependencies.
- Business rules live in the domain (entities/value objects), not in handlers or endpoints.
- Expected failures return `Result<T>`; exceptions are for bugs and infrastructure faults.
- Modules communicate through events behind `IEventBus` so the broker can be swapped in later without callers changing.

## Code rules
- Every async method takes and forwards a `CancellationToken`.
- No `async void`, no `.Result`/`.Wait()`, no static mutable state, no `new HttpClient()` (use IHttpClientFactory).
- Dispose what you own; DbContext is scoped; never capture scoped services in singletons.
- Validate at the boundary (FluentValidation); the domain still protects its own invariants.
- Never log secrets or PII. Use structured logging templates, not string interpolation.
- Money is `decimal` with an explicit ISO currency code (MVP accepts INR only); time comes from `TimeProvider`, never `DateTime.Now`.
- Product decisions and invariants live in `docs/01-requirements.md`; module boundaries in `docs/02-bounded-contexts.md`. Do not contradict them without an ADR.
- Domain model, state machines and where each invariant is enforced: `docs/03-domain-model.md`. Seat claiming uses one atomic conditional UPDATE with `SKIP LOCKED` (ADR-0002); never add app-level seat locks or blocking row locks.
- Nullable reference types on; warnings are errors.

## Failure model (src/Shared, commit 6)
- Expected failure => return `Result` / `Result<T>` with an `Error` (`Error.NotFound/Conflict/Validation/...("Module.Thing.Reason", "message")`).
  Error codes are stable API: `Module.Aggregate.Reason`. Never put secrets/PII in codes or descriptions.
- Bug or infrastructure fault => throw. `Guard` / BCL `ThrowIf*` helpers are for programmer errors, never for user input.
- `Error.Type` is business-level and knows nothing about HTTP; the Host maps it to status codes (commit 10).
- Never read `.Value` / `.Error` without checking `IsSuccess` / `IsFailure` (they throw by design). Prefer `Match`, `Map`, `Bind`.
- Prefer built-in `ArgumentNullException.ThrowIfNull` etc.; add to `Guard` only what the BCL lacks.

## Domain modelling (src/Shared/Domain, commit 7)
- Entities derive `Entity<TId>`; aggregate roots derive `AggregateRoot<TId>`. Ids are strongly typed `readonly record struct XxxId(Guid Value)`; default ids are rejected.
- Value objects are `sealed record`s with a private validating constructor, get-only properties and factories (ADR-0004). No ValueObject base class.
- Aggregates raise domain events with `Raise(...)`; infrastructure collects them with `PullDomainEvents()` after a successful save. Never publish from inside the domain.
- Domain methods take the current time as a parameter (`DateTimeOffset now`, UTC); the application layer supplies it from `TimeProvider`.
- Domain events stay in a module; cross-module facts are separate integration events in `*.Contracts`.
- Aggregates are not thread-safe: one instance per unit of work, never shared across threads.

## Testing rules
- Name: `Method_Scenario_ExpectedResult`. One behavior per test.
- Unit tests for the domain (no mocks needed). Integration tests use real Postgres via Testcontainers.
- Don't mock what we own (DbContext, our own domain). Mock only true external boundaries.
- Every concurrency claim needs a test that fires parallel requests.

## Commands
- Build: `dotnet build` (warnings are errors; a clean build is a precondition for every commit)
- Test: `dotnet test`
- Architecture rules only: `dotnet test tests/Ticketing.Architecture.Tests`
- Run the API: `dotnet run --project src/Host/Ticketing.Host`
- Format check (also run by CI): `dotnet format whitespace Ticketing.slnx --verify-no-changes`; fix with the same command without the flag
- CI (`.github/workflows/ci.yml`) must stay equivalent to the local commands above. Actions are pinned to commit SHAs with a version comment; never switch them to floating tags.
