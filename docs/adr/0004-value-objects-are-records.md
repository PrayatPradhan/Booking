# ADR-0004: Value objects are sealed records; no `ValueObject` base class

- **Status:** Accepted
- **Date:** 2026-12-15

## Context
The classic DDD toolkit has a `ValueObject` base class: subclasses list their "equality components" and the base builds
`Equals`/`GetHashCode`. That pattern predates C# records. The roadmap for commit 7 originally listed such a class.
A value object is defined by its values (two `Money(500, "INR")` are the same), is immutable, and must be valid when it exists.

## Decision
Value objects are **`sealed record` (or `readonly record struct`) types with a private constructor that validates and
public factory methods**, exactly the shape of `Ticketing.Shared.Results.Error`. We will **not** add a `ValueObject` base class.
Entities (identity-based equality) get `Entity<TId>` and `AggregateRoot<TId>`; they genuinely need custom equality.

## Alternatives considered
| Option | Pros | Cons | Why not |
|---|---|---|---|
| `ValueObject` base class with `GetEqualityComponents()` | Familiar from DDD books; handles collection members | Boilerplate per type; two ways to model a value (record vs base class); hand-written equality can drift from the fields | Violates "one obvious way"; the benefit applies only to a case we do not have |
| Plain `record` with a public constructor | Least code | Anyone can build an invalid value; positional properties allow `with { Amount = -1 }` which bypasses validation | Breaks "an object that exists is valid" |
| **Sealed record, private ctor, get-only properties, factories** | Value equality and `ToString` generated and always correct; immutability and validation preserved (`with` cannot set get-only properties); less code | Records compare collections by reference | Chosen |

## Consequences
- **Good:** less code to write and review; equality can never go out of sync with the fields; one pattern across Domain.
- **Bad:** a value object that contains a collection (e.g. a list of seat refs) will compare by reference.
  Mitigation: model such a thing as an immutable collection wrapper with explicit equality, or reconsider the model.
- **Revisit when:** we meet a value object that needs collection members or custom equality semantics in more than one place.
  Then add `ValueObject` for exactly that case and record why in a new ADR.
