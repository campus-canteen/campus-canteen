---
name: code-review
description: Read-only code review of a .NET minimal-API repository with vertical slices and CQRS (CampusCanteen or a classmate's project) that returns exactly one Markdown table of verified findings — number, File:Line, Severity, Category, Problem, Proposed fix — sorted by severity, with a one-line summary first. Never edits anything and never invents problems. Use when asked to review the code, a folder, a branch or a PR, or to produce REVIEW.md content.
allowed-tools: Read, Grep, Glob
---

# code-review: one verified table, nothing invented

This skill **reads only**. It never uses Edit, Write, NotebookEdit or Bash, never runs a build, and never changes a file. Its whole output is a summary line and one table. Anything else (writing `REVIEW.md`, fixing findings) is a separate step the user asks for.

## When to use

- "Review the code / this folder / this branch / PR #n."
- Producing the tables for `REVIEW.md` (Sprint 2): our repository, and a classmate's repository.

## Scope

- Default: every `.cs` file under `src/` and `tests/` of the repository at hand, plus `README.md` and `CLAUDE.md` (if any) as the source of that project's own rules.
- When given a path, a branch diff or a PR: only those files, but read enough surrounding code to judge them.
- **A classmate's repository:** judge it by the shared assignment rules (below) and by its **own** README conventions, never by CampusCanteen-specific rules (rule IDs, error codes, `/api/v1`).

## Severities (defined)

| Severity | Means |
| --- | --- |
| **Critical** | Wrong behaviour or data: a domain invariant can be broken, an expected failure throws (500), state changes in a query, a test that cannot fail, a broken build |
| **Major** | A rule of the architecture or the assignment is broken, but behaviour is still right today: business logic in an endpoint, a handler that skips the result type, an endpoint using a repository, a missing failure test for a slice, a fake that hides behaviour |
| **Minor** | Clarity and consistency: naming, a misleading comment, a test name outside the convention, small duplication |

## Categories (fixed — use exactly these six)

| Category | What to check |
| --- | --- |
| **slice boundaries** | Each use case in its own folder; endpoint ↔ handler ↔ domain only; no slice calling another slice's handler; no shared "service" bag; endpoints don't touch repositories |
| **CQRS violations** | Commands change state, queries never do (no unit of work, no mutating domain call in a query); hand-written handlers behind interfaces, registered in DI; no mediator library |
| **domain invariants** | State valid from the inside: private setters, read-only collections, validation in factories and methods; rules in the domain, not in endpoints or handlers; ids created by the entity |
| **test quality** | Arrange-Act-Assert; one behaviour per test; no logic in tests; `[Theory]` for variants; hand-written fakes; fake clock; tests mirror the production folders; assertions check behaviour; integration tests assert status, body and database state |
| **naming** | `<ClassUnderTest>Tests`, `Given_<state>_When_<action>_Then_<expected>`; slice-prefixed file names; names that say what the thing is |
| **error handling** | Expected failures as a result type, never thrown; one place maps errors to HTTP; consistent status codes; no swallowed exceptions; no `null` for "not found" |

## Method

1. Read the project's README (and `CLAUDE.md`) for its own rules. List the files in scope with Glob.
2. Walk the categories one by one, using Grep for the cheap signals:
   - `throw new` in handlers or the domain;
   - `IUnitOfWork` or a repository in a query handler or an endpoint;
   - `DateTime.Now` / `UtcNow` / `Today`;
   - `Guid.NewGuid()` outside an entity factory;
   - `if (` or `for` inside a test method;
   - `Mock<`.
3. **Verify every finding** before writing it:
   - Read the exact lines, and quote the line number you saw. Never estimate it.
   - Re-check that the cited line is the problem line, not its method signature.
   - Drop anything you cannot point to.
4. One row per problem location. If the **same** problem repeats in more than 3 places, write one row at the first location and list the others in *Problem* (`also at A.cs:12, B.cs:40`).
5. Sort by severity (Critical, Major, Minor), then by file path, then by line.
6. Proposed fix: one concrete change someone can make. Name the method, the type or the line to change, not "consider improving".

## Output format (exactly this, nothing before or after)

```markdown
**Summary:** 1 Critical · 2 Major · 1 Minor (4 findings) in `src/`, `tests/` of CampusCanteen.

| # | File:Line | Severity | Category | Problem | Proposed fix |
| --- | --- | --- | --- | --- | --- |
| 1 | src/CampusCanteen.Domain/DailyMenus/DailyMenu.cs:118 | Critical | domain invariants | `ReleasePortions` lets `PortionsLeft` exceed `PortionsTotal` when called twice for one order | Return `DailyMenuErrors.ReleaseExceedsReserved` when `quantity > PortionsReserved` |
| 2 | src/CampusCanteen.Api/Features/MenuItems/GetMenuItems/GetMenuItemsHandler.cs:21 | Major | CQRS violations | The query handler injects `IUnitOfWork` and saves | Remove `IUnitOfWork` from the constructor and the `SaveChangesAsync` call |
| 3 | tests/CampusCanteen.Api.Tests/Features/Orders/PlaceOrder/PlaceOrderHandlerTests.cs:44 | Major | test quality | A `foreach` inside the test hides which input failed | Turn it into a `[Theory]` with one `[InlineData]` per input |
| 4 | tests/CampusCanteen.Domain.Tests/MenuItems/MenuItemTests.cs:30 | Minor | naming | `CreateWorks` does not follow `Given_<state>_When_<action>_Then_<expected>` | Rename to `Given_ValidInput_When_Creating_Then_ReturnsActiveItem` |
```

**When nothing is found**, the whole output is this one line, with no table:

```markdown
**Summary:** No findings in `src/`, `tests/` of CampusCanteen. Checked all six categories.
```

## Rules

- Never invent a problem to fill the table; an empty review is a valid result.
- Every row cites a file that exists and a line that shows the problem.
- Paths are relative to the repository root, with forward slashes.
- Only the six categories and three severities above.
- No praise, no general advice, no text outside the summary and the table.
