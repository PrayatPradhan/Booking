# ADR-0003: Build quality gates and pinned test stack

- **Status:** Accepted
- **Date:** 2026-12-14

## Context
Conventions that live only in documents erode. We want style, nullability, analyzer findings and module
boundaries to be enforced by the build, from the first line of code, when enforcement is cheapest.
We also need a test stack that is free to use for the whole life of the project.

## Decision
1. **Warnings are errors** for every project (`Directory.Build.props`): nullable reference types on,
   built-in .NET analyzers at the `Recommended` level, `.editorconfig` style rules enforced during `dotnet build`
   (`EnforceCodeStyleInBuild`), NuGet vulnerability audit failing the restore (`NU1901` to `NU1904`).
2. **Central Package Management** (`Directory.Packages.props`): the only place that contains package versions.
3. **SDK pinned** with `global.json` (`10.0.100`, roll forward within feature bands) so every machine and CI builds the same way.
4. **Architecture tests** (`Ticketing.Architecture.Tests`) fail the build when layers or modules are crossed
   (see `docs/02-bounded-contexts.md`). A meta-test fails if a project under `src/` is not covered, and a self-test proves the
   rule engine detects violations.
5. **Test stack:** NUnit **4.6.1** + NUnit3TestAdapter 6.4.0 + FluentAssertions **7.2.2** + NetArchTest.Rules 1.3.2.

## Alternatives considered
| Option | Pros | Cons | Why not |
|---|---|---|---|
| Warnings as warnings, fix "later" | No friction early | Never fixed; real problems hide in the noise | The gate is cheapest on an empty codebase |
| FluentAssertions 8.x | Newest | Requires a paid commercial license from Xceed for commercial use | License risk for little benefit; 7.x is Apache-2.0 and API-compatible for our use |
| AwesomeAssertions / Shouldly | Free, maintained | Different package than the one you asked to learn | Revisit if we ever need a post-7.x fix |
| NUnit 5.0.0 | Newest | Brand new major release; ecosystem still catching up | A teaching repo should not also be a guinea pig; 4.6.1 is mature. Revisit after NUnit 5 settles |
| Conventions in a wiki only | Zero tooling | Not enforced | See context |

## Consequences
- **Good:** a contributor gets build errors for unused usings, missing braces, wrong naming, nullability holes, a vulnerable
  dependency, or a module reaching into another module. Review time goes to design.
- **Bad:** more friction when adding code; occasionally a rule needs a justified suppression
  (each suppression must say why, as `CA1716` does in `.editorconfig`).
- **Revisit when:** FluentAssertions 7.x stops working on a new .NET, NUnit 5 matures, or an analyzer rule produces more noise than value.

## Verified during implementation
Gates were proven by deliberately breaking them: sloppy code failed the build (IDE0161, IDE0011, CA1852, CS8981);
naming violations failed only after `IDE1006` was set explicitly; an uncovered project under `src/` failed the meta-test.
