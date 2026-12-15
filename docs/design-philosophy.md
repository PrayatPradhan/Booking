# Design philosophy: how to think about a class

A living guide for engineers growing from mid to senior. Each section is a **principle**, tied to a real decision in this
repo. After every commit we add the principle that commit taught (see the log at the bottom).

---

## 1. Start from the problem, not the class
Do not begin with "let me write a `Result` class". Begin with a question:

> When something goes wrong in this system, how will the code say so?

An operation can end three ways: it worked; it failed in an **expected** way (seat already taken); it failed in an
**unexpected** way (database is down). Treating all three the same is the classic mid-level mistake: a normal outcome
looks like a crash, the method signature lies about what can happen, and callers forget to catch.

So the first decision is a **rule**, written in plain words:

> Expected failures are *values* (returned). Unexpected failures are *exceptions* (thrown).

Classes are that rule made concrete. Decide the rule first, then write the classes.

## 2. Five questions to ask about any class
| # | Question | Example (commit 6) |
|---|---|---|
| 1 | What can go wrong when someone uses this? | A caller reads `.Value` on a failure |
| 2 | Can I make the wrong thing **impossible**, not just discouraged? | A `Result` cannot be both success and failure |
| 3 | What is the smallest thing that solves *today's* problem? | No `MapAsync`, no error lists yet |
| 4 | How will a tired developer misuse it at 5pm? | Forget to check `IsSuccess` |
| 5 | How do I *know* it works? | Tests first, then break the code on purpose |

## 3. Principles, with the decision that taught each

### Make invalid states unrepresentable
`Result` stores **one nullable `Error`**, and `IsSuccess` is derived (`_error is null`). The naive design has two fields
(`bool IsSuccess`, `Error? Error`) that can disagree, so every method would have to defend against nonsense.
With one field the contradiction has nowhere to live.
> Design the data so wrong states do not exist, instead of writing code to catch them.

### Fail fast, close to the cause
Reading `.Error` from a success, or `.Value` from a failure, **throws**. Returning `null` or `default` spreads: the bad
value travels and crashes three layers away with no clue why. For `Result<int>`, returning `0` is worse than crashing,
because `0` looks like a legitimate answer. A test named `...ThrowsInsteadOfReturningDefault` records the reason.
> A loud error at the point of misuse beats a quiet wrong answer later.

### An object that exists must be valid
`Error` has a private constructor that rejects a blank code, and public factories (`Error.NotFound(...)`) that force the
caller to name the category. You cannot build a half-valid error.
> Validate in the constructor. If the object exists, it is valid.

### Close by default, open later
`Error` is `sealed`; `Result<T>` is `sealed`. We have not designed for inheritance, so we do not allow it.
Unsealing later is free; taking inheritance away later breaks everyone.
> Make things as closed as possible today. Opening up is cheap; closing down is a breaking change.

### Inner code describes meaning; outer code decides presentation
`ErrorType.NotFound` says what happened. It does **not** say 404. `Shared` is used by background jobs and message
consumers that have nothing to do with HTTP; if it knew about status codes, every module would be quietly coupled to the web.
The Host owns one small mapping function (commit 10).
> The dependency rule in miniature: inner layers never know about outer ones.

### Let the type system do the work
`Result.Success(5)` lives on the **non-generic** class so the compiler infers `int` (no `Result<int>.Success(5)`
ceremony). An analyzer (CA1000) also discouraged static members on generic types; we treated that as a design hint, not an obstacle.
`Result<T>` derives from `Result`, so helpers can accept either.
> If the compiler can catch a mistake, it should, so a test or a reviewer never has to.

### YAGNI: build what is needed now
`Map`, `Bind` and `Match` cover how results are actually used ("handle both outcomes", "transform the value",
"chain another step that can fail"). We did **not** add `MapAsync`, `Ensure`, `Combine` or error lists: nothing needs them yet.
Code that does not exist has no bugs and no maintenance cost. When a later commit needs one, it arrives with a test.
> Do not build for an imagined future. Build for today's use case and keep the design easy to extend.

### One obvious way to do each thing
.NET already has `ArgumentNullException.ThrowIfNull`, `ThrowIfNullOrWhiteSpace`, `ThrowIfNegative`. Our `Guard` class has
only the **two** checks the framework lacks (`NotDefault`, `NotEmpty`). A big `Guard` that duplicates the framework creates two
ways to do one thing, and every reader wonders which is right.
> Use the framework first. Add only the gap.

### Bug versus expected outcome, applied everywhere
| Situation | Mechanism |
|---|---|
| User input is wrong; a business rule says no | Return a `Result` with an `Error` |
| The calling code is wrong (null where never allowed, misuse of an API) | Throw (`Guard`, `ThrowIf*`, `InvalidOperationException`) |
| Infrastructure fails (DB down, timeout) | Exception, handled at the edge (commit 10) |

## 4. The process (a repeatable template)
1. **State the rule in words** before any code.
2. **List what can go wrong** for a user of the class.
3. **Write the tests first.** Writing a test is designing the API from the *caller's* side, before you are attached to an
   implementation. Test names should read like sentences: `Map_OnFailure_PropagatesErrorWithoutCallingTheFunction`.
4. **See it fail** (red), **make it pass** (green), then **break it on purpose** (mutation check) to prove the tests can fail.
   If you have never seen a test fail, you do not know it can.
5. **Write down the why** (comment, `CLAUDE.md`, ADR) so the reason outlives your memory.

## 5. Pre-submit checklist for a new class
- [ ] Can someone construct it in a state that makes no sense? Move the rule into the constructor.
- [ ] Does any method return something misleading on failure (`null`, `0`, empty)? Throw or return a `Result`.
- [ ] Am I adding something nobody has asked for yet? Delete it.
- [ ] Does it know about something outside its layer (HTTP, database, another module)? Invert the dependency.
- [ ] Could the compiler catch this mistake instead of a test? Use a type.
- [ ] Is every public member covered by a test that has been seen to fail?
- [ ] Is there one obvious way to do each thing, or did I duplicate the framework?

## 6. The one-sentence version
> A good class makes the **right thing easy**, the **wrong thing hard or impossible**, and says **why** when it refuses.

---

## Principle log (append one entry per commit)
| Commit | Principle it taught |
|---|---|
| 4 | A gate you have never seen fail is a hope, not a control: prove quality gates by breaking them |
| 4 | Guard against silent holes: a rule that checks nothing looks like safety |
| 6 | Make invalid states unrepresentable; fail fast; YAGNI; one obvious way (sections above) |
| 7 | **Question the plan.** A roadmap item (`ValueObject` base class) was dropped because a language feature (records) already does the job; record the deviation in an ADR |
| 7 | **Make the safe way the only way:** `PullDomainEvents()` (get-and-clear in one step) instead of a `Get` + `Clear` pair people forget |
| 7 | **Identity vs value:** entities are equal by *type + id*; values by their fields. Two different types sharing a raw id are not the same thing |
| 7 | **Inject time, don't read it:** domain methods take `now` as a parameter, so tests are deterministic and the domain stays pure |
| 7 | A compiler warning on a test (`x == x`) is the language telling you the test is not testing what you think |
