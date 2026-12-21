---
name: code-review
description: Code review of the CampusCanteen repository (.NET minimal APIs, vertical slices, CQRS) that produces exactly one Markdown table of verified findings — number, File:Line, Severity, Category, Problem, Proposed fix — sorted by severity, with a one-line summary first. Never changes code and never invents problems. At a sprint's end it appends that sprint's entry to REVIEW.md; any other review returns the table. Use when asked to review the code, a folder, a branch, a teammate's PR or the commits pulled since a given commit, and for the sprint-end review.
allowed-tools: Read, Grep, Glob, Edit, Write
---

# code-review: one verified table, nothing invented

This skill **never changes code**. It reads, and the one file it may write is `REVIEW.md`: at a sprint's end it appends that sprint's entry; any other review (a PR, a branch, a folder) returns the summary line and the table in the reply, and goes into `REVIEW.md` only when asked. It never uses Bash and never runs a build. Fixing findings is a separate step.

Running checks is not part of it either: the caller runs `dotnet build`, `dotnet format --verify-no-changes`, the tests with coverage and Newman separately and reports them next to the table. A failing check becomes a row only when a file and line show its cause.

## Context (read this instead of exploring)

- **The project's rules:** `CLAUDE.md` (hard rules), README §5 (R1 to the latest, where each is enforced; read the list, since rules are added each sprint), §6 (use cases), §7 (routes, error → HTTP), §8 (layout, how queries read), §11 (test conventions, coverage target 100%), §15 (decisions, D1 to the latest; each one's context and consequences in its ADR, `docs/adr/NNN-*.md`).
- **The conventions each area must follow** are the other skills: `cqrs` (slices, handlers, endpoints), `efcore-sqlite-repositories` (persistence), `unit-testing` and `integration-testing` (tests), `postman-newman` (the Postman collection), `angular-frontend` (the UI in `frontend/src`), `frontend-testing` (specs and end-to-end tests) and `ml-forecasting` (the forecast, its series, calendar, fallback, log and tools). Judge code against them.
- **Layout:** `src/CampusCanteen.Domain` (aggregates `Accounts`, `MenuItems`, `DailyMenus`, `Orders`, `Carts`, `Ratings`, `Wallets`, `Notifications`, `Waitlists`, `Favourites`, `Audit`; `Common/`), `src/CampusCanteen.Api` (`Features/<Resource>/<Slice>/`, `Common/` with `Auth/` and `Email/`), `src/CampusCanteen.Infrastructure/Persistence`, `src/CampusCanteen.Forecasting` (the AI module), `tools/` (Seed, Evaluate), `tests/` (Domain, Api handler, integration tests; `Shared/TestClock.cs`), `postman/`, `frontend/` (`src/app/` with its `*.spec.ts`, `src/testing/`, `e2e/`; README §8.5).
- **Don't open:** `coverage/`, `bin/`, `obj/`, `frontend/node_modules/`, `frontend/dist/`, `frontend/.angular/`.

## When to use

- "Review the code / this folder / this branch / PR #n."
- A teammate's work after a pull: the caller gives the changed files (for example `git diff --name-only <base>..HEAD`).
- **The end of every sprint:** the whole repository on `main`, written to `REVIEW.md` (below).

## Scope

- Default: every `.cs` file under `src/` and `tests/`, every `.ts` file under `frontend/src/` and `frontend/e2e/`, plus the README (`README.md` and its chapters in `docs/readme/` and `docs/sprints/`) and `CLAUDE.md` as the source of the project's rules.
- When given a path, a branch diff, a PR or a list of changed files: only those files (Postman and docs included when listed), but read enough surrounding code to judge them.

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
| **test quality** | Arrange-Act-Assert; one behaviour per test; no logic in tests; `[Theory]` for variants; hand-written fakes; fake clock; tests mirror the production folders; assertions check behaviour; integration tests assert status, body and database state; every Postman request checks its status and code and the folder can run on its own |
| **naming** | `<ClassUnderTest>Tests`, `Given_<state>_When_<action>_Then_<expected>`; slice-prefixed file names; names that say what the thing is |
| **error handling** | Expected failures as a result type, never thrown; one place maps errors to HTTP; consistent status codes; no swallowed exceptions; no `null` for "not found" |

For `frontend/` files the same six categories apply, as `angular-frontend` and `frontend-testing` define them: **slice boundaries** = components call typed services in `core/api/`, never `HttpClient`, and a page loads its own data; **CQRS violations** = a read (GET) that changes state, a write sent from a read path; **domain invariants** = a business rule decided in the UI instead of the API, or the browser clock / a hardcoded cutoff used for a canteen date; **test quality** = the spec rules (no real server or clock, every request and refusal asserted) and the end-to-end rules (re-runnable, no fixed dates or names, no `waitForTimeout`); **naming** = `cc-` selectors, `<name>.component.ts`, `given … when … then …` specs; **error handling** = a refusal not shown through `problemMessage`, a swallowed error.

## Method

1. Read the README sections and skills that *Context* names for the files in scope; list the files with Glob.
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

## The sprint-end entry in `REVIEW.md`

Append one section at the end of `REVIEW.md`, after the last sprint's. The caller gives the sprint number, the date, the short commit of `main` and the results of the checks it ran; never guess them.

```markdown
## Sprint <N> · <YYYY-MM-DD> · `main` at `<short commit>`

Reviewed: `src/`, `tests/` and `postman/`, judged against the README (`docs/readme/`), CLAUDE.md and the skills. Checks run by the caller: build <0 warnings>, format <clean>, tests <n/n>, coverage <lines %, branches %>, Newman <passed/total>.

### Findings

<the summary line and the table, exactly as in Output format>

### Resolution

| # | Decision | Where |
| --- | --- | --- |
| 1 | *open* | |
```

- One *Resolution* row per finding, every row *open* at first. Whoever fixes a finding fills its row in the same PR: **Fixed** (with the PR number) or **Kept** (with the reason).
- Earlier entries are never rewritten, except to fill their *Resolution* rows.
- With no findings, the entry holds the one-line summary and no *Resolution* table.

## Rules

- Never change code, tests, Postman or docs; the only file this skill writes is `REVIEW.md`.
- Never invent a problem to fill the table; an empty review is a valid result.
- Every row cites a file that exists and a line that shows the problem.
- Paths are relative to the repository root, with forward slashes.
- Only the six categories and three severities above.
- No praise, no general advice, no text outside the summary and the table (and, in `REVIEW.md`, the entry's heading, scope line and *Resolution* table).
- If the review shows a gap in a skill (a rule the code broke that no skill states), say so after the table; fixing the skill and its entry in the skill log (`docs/prompts/`) is the caller's step (D26).
