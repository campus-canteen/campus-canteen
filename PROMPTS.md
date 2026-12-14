# PROMPTS.md: skill log

The memory of our skills in `.claude/skills/`: every change to a `SKILL.md`, and every run that taught us something (wrong output, a missing rule, a better way to ask), so later runs do not repeat earlier mistakes (README D26). A run that went as expected needs no entry. In Sprint 2 the assignment required an entry for every run (entries 1–7).

Each entry says what we asked, which skill ran, what it produced, and what we changed in the skill and why. The [before/after section](#skill-improvements-before--after) keeps the evidence of skills improved after bad output: the rule before, what it produced, the rule after and the re-run. Read the entries of a skill before a large run with it.

| Skill | Use it for |
| --- | --- |
| [`cqrs`](.claude/skills/cqrs/SKILL.md) | A slice: command or query, hand-written handler, thin endpoint, DI; the domain changes it needs |
| [`efcore-sqlite-repositories`](.claude/skills/efcore-sqlite-repositories/SKILL.md) | Persistence: mappings, repositories, read interfaces, the unit of work |
| [`unit-testing`](.claude/skills/unit-testing/SKILL.md) | Domain and handler tests, 100% coverage, the coverage report |
| [`integration-testing`](.claude/skills/integration-testing/SKILL.md) | Real HTTP on in-memory SQLite, status, body and database state |
| [`postman-newman`](.claude/skills/postman-newman/SKILL.md) | The Postman collection: layout, checks on every request, every error code, re-runnable in Newman |
| [`angular-frontend`](.claude/skills/angular-frontend/SKILL.md) | The desktop UI in `frontend/`: pages, components, typed services, models, the API's clock (D31) |
| [`frontend-testing`](.claude/skills/frontend-testing/SKILL.md) | Frontend specs (Vitest on jsdom) and end-to-end flows (Playwright), re-runnable on one database |
| [`ml-forecasting`](.claude/skills/ml-forecasting/SKILL.md) | The AI module: SSA fitted per request, the baseline and fallback, the series and calendar, the forecast log, the Seed and Evaluate tools |
| [`code-review`](.claude/skills/code-review/SKILL.md) | A read-only findings table for the repository, a branch or a teammate's PR |

**How to log:** one entry per skill change or lesson, numbered on from the last one (numbers never change), newest last, in the template at the end of the log. When a skill produced wrong output, add a before/after section too.

## Log

Entries 1–7 are Sprint 2 (all five skills, run in the assignment's order); entries from 8 on are Sprint 3 onward.

### 1 · 2026-10-28 · The five skills written (no skill run)

- **Asked:** "Build the skills and the log file the assignment asks for, so we can use them for the rest of Sprint 2."
- **Skill:** none. This entry records how the skills were written.
- **Result:** five `SKILL.md` files and this log. Before writing them we checked the facts they depend on:
  - the test package set (xunit 2.9.3, runner 3.1.5, Test SDK 18.11.0, coverlet 10.1.0, FluentAssertions 7.2.2) restores and runs on net10.0;
  - the installed ASP.NET Core runtime is 10.0.12, so EF Core and `Mvc.Testing` are pinned to 10.0.12;
  - CA1502 measured `DailyMenu.Update` at a cyclomatic complexity of 18 (teacher feedback).
- **Decided while writing:**
  - `unit-testing` switches off **CA1707** for `tests/` only. Our build treats warnings as errors, and CA1707 rejects the underscores the assignment's `Given_<state>_When_<action>_Then_<expected>` names require (found with a throwaway test project).
  - `code-review` is limited to `Read`, `Grep`, `Glob` (`allowed-tools`), so it cannot edit.
  - The Sprint 1 feedback goes into `cqrs` (ids with `Guid.CreateVersion7()` created by each entity, complexity ≤ 10) and `efcore-sqlite-repositories` (`ValueGeneratedNever()` on every key).

### 2 · 2026-10-28 · `cqrs`: all 11 slices to commands and queries, Sprint 1 feedback fixed

- **Asked:** "Start with the cqrs skill." (Convert all 11 Sprint 1 slices into commands and queries with hand-written handlers, fix the Sprint 1 feedback on ids and cyclomatic complexity, add the Sprint 2 cross-aggregate rules R9, R12, R13 and R14.)
- **Skill:** `cqrs`
- **Result:**
  - **Slices:** 11 commands and queries with their handlers, registered explicitly in `MenuItemsHandlers.cs` and `DailyMenusHandlers.cs`. Every endpoint is two statements (`request.ToCommand()` → handler → map the result) and never touches a repository or the domain. No query handler injects `IUnitOfWork`.
  - **Shared pieces:** `ICommandHandler`, `IQueryHandler`, `IUnitOfWork` (in-memory no-op) and `ResultList.CreateAll`.
  - **Ids (D21):** every entity creates its own id with `Guid.CreateVersion7()`. `MenuItem.Create` takes no id, and `MenuItem.IdRequired` is gone.
  - **Complexity (D22):** CA1502 is enforced at 10 through `CodeMetricsConfig.txt`. The highest method is now **7** (`DailyMenu.Update` was **18**). Lowering the threshold to 6 in a scratch copy makes the build fail, so the guard is active.
  - **New rules over HTTP:**
    - R12: `MenuItem.DuplicateName` 409 on create and on rename;
    - R13: `MenuItem.InUse` 409;
    - R9: `DailyMenu.UnknownMenuItem` 422 and `MenuItem.Inactive` 422, on publish and on update;
    - R14: `DailyMenu.Locked` 422 on update and delete after today's 10:00 cutoff.
  - **Checks:** `dotnet build` 0 warnings; `dotnet format` clean; **Newman 56 requests, 161/161 assertions** (routes and contracts unchanged).
  - **README:** §4, §5, §7, §8, §12 (feedback deliverable ticked) and §13 synced.
- **Skill change:** yes, three rules (see [before → after 1](#1--cqrs-check-cross-aggregate-rules-before-changing-the-aggregate)):
  1. the order of steps in a command handler (a real bug, reproduced);
  2. the endpoint-mapping convention (`ToCommand()` / `ToQuery()` on the request);
  3. one shared helper for a rule used by two handlers, which keeps `Guid.Empty` errors in the domain.

### 3 · 2026-10-28 · `efcore-sqlite-repositories`: EF Core + SQLite behind the same interfaces

- **Asked:** "Start the efcore-sqlite-repositories skill." (Replace the in-memory repositories and unit of work with EF Core + SQLite implementations of the same interfaces, without changing anything under `src/CampusCanteen.Api/Features/`.)
- **Skill:** `efcore-sqlite-repositories`
- **Result:**
  - **Persistence:** `CampusCanteenDbContext`, four entity configurations, `EfMenuItemRepository`, `EfDailyMenuRepository`, `EfUnitOfWork` and `UtcDateTimeConverter`. The `InMemory/` folder is deleted.
  - **Packages:** EF Core SQLite **10.0.12**, with every `Microsoft.*` package on the same patch.
  - **Domain:** two private EF-only constructors (`DailyMenu`, `PickupSlot`).
  - **Startup:** `Program.cs` passes the configuration to `AddInfrastructure` and calls `EnsureDatabaseCreated` (D23). Those are its only changes.
  - **`Features/`:** 0 files changed (checked with `git status`).
  - **Build and formatting:** `dotnet build` 0 warnings (CA1502 included); `dotnet format` clean.
  - **Newman:** **56 requests, 161/161 assertions** on a fresh `canteen.db`, and again on the same file after a restart. The data survives the restart.
  - **Throwaway EF check, 19/19** (scratch console; the real tests come from `unit-testing` / `integration-testing`):
    - Price round-trip;
    - NOCASE name lookup (R12);
    - dish in use (R13);
    - AlreadyPublished (R9);
    - **two `DbContext`s on one entry: the second save returns `Concurrency.Conflict` and `PortionsLeft` stays 0** (R4/R5, D14);
    - an update adds a dish as an `INSERT` (D21) and keeps the kept dish's id and reservations;
    - removed children are deleted;
    - the FK `Restrict` refuses deleting a dish on a menu;
    - deleting a menu cascades.
  - **README:** §8.2, §9.2, §13, §16, D19 and D23 synced. A false claim (the API already runs in "WAL mode with a busy timeout") is corrected to "planned with the load test".
- **Skill change:** yes, the child relationships must be required (see [before → after 2](#2--efcore-sqlite-repositories-child-relationships-must-be-required)).

### 4 · 2026-10-28 · `unit-testing`: domain and handlers, 100% covered

- **Asked:** "Start the unit-testing skill." (Unit tests for the whole domain and all 11 handlers, with hand-written fakes, 100% line and branch coverage measured with coverlet and ReportGenerator, the coverage report, README §11 and §17.)
- **Skill:** `unit-testing`
- **Result:**
  - **Projects:** `tests/CampusCanteen.Domain.Tests` (**123 tests**) and `tests/CampusCanteen.Api.Tests` (**73 tests**), mirroring the production folders.
  - **Hand-written fakes:**
    - `FakeMenuItemRepository` and `FakeDailyMenuRepository` honour the interfaces' error contract and can fail on demand;
    - `FakeUnitOfWork`, `TestClock` (`MondayMorning()` = Mon 2 Nov 2026 09:30 Bucharest), and two builders.
    - No mocking library.
  - **Conventions:** every name matches `Given_*_When_*_Then_*`; no `if`, loop, `switch` or `try` in a test; no real clock; no shared mutable state (checked with `grep`); rule tests carry `[Trait("Rule", "R…")]`.
  - **Coverage:** **100%: 665/665 lines, 232/232 branches, 146/146 methods** of the domain and the 11 handlers (plus `DishAvailability`). The report is in `coverage/report/`.
  - **Build and formatting:** `dotnet build` 0 warnings; `dotnet format` clean.
  - **Setup:** pinned test packages; `tests/.editorconfig` (CA1707 off for tests only); `tests/coverage.runsettings`; ReportGenerator as a local tool (`.config/dotnet-tools.json`).
  - **README:** §11 (fakes, coverage, full exclusion table), §12 (two deliverables ticked), §13 and §17 (the 5 lines).
- **Skill change:** yes, twice, both found by measuring:
  - the coverage filter silently dropped every handler (see [before → after 3](#3--unit-testing-the-coverage-filter-must-not-drop-the-handlers));
  - the skill left no honest way to reach 100% on code a unit test cannot reach (see [before → after 4](#4--unit-testing-unreachable-code-test-the-guard-exclude-only-ef-only-constructors)).

### 5 · 2026-10-28 · `integration-testing`: real HTTP on in-memory SQLite, all 11 slices

- **Asked:** "Start the integration-testing skill." (Integration tests for all 11 slices through `WebApplicationFactory<Program>` on in-memory SQLite, with a fresh database per test, asserting status code, response body and database state, and at least one happy path and one failure per slice.)
- **Skill:** `integration-testing`
- **Result:**
  - **Project:** `tests/CampusCanteen.Api.IntegrationTests` with **29 tests**, mirroring the slice folders.
  - **`CanteenApiFactory`:** one open `DataSource=:memory:` connection per factory, the app's `DbContext` moved onto it, `TimeProvider` replaced by a `TestClock` (Mon 2 Nov 2026 09:30 Bucharest). One factory per test class instance, so every test starts on an empty database; no fixtures, no static state.
  - **Coverage of the slices:** all **11 slices** have a happy path and at least one failure, preferring domain codes:
    - `MenuItem.DuplicateName`, `MenuItem.InUse`, `DailyMenu.AlreadyPublished`, `MenuItem.Inactive`;
    - `DailyMenu.Locked` (clock moved past 10:00), `DailyMenu.BelowReserved`, `DailyMenu.UnknownMenuItem`, `DailyMenu.InUse`, and others.
    - **The bug from before/after 1 is covered end to end:** a rename refused with 409 leaves both names unchanged in SQLite.
  - **Assertions, checked by a script over every test method:** status code, body (response type or the `ProblemDetails` `code`) and database state, read through a fresh `DbContext` with `AsNoTracking`. `Given_When_Then` names, no logic in tests.
  - **Test runs:** **29/29 alone, twice in a row**, and with the whole suite: **225 tests** (123 + 73 + 29). The collection runs test classes in parallel, which also shows the tests are independent.
  - **No stray file:** no `canteen.db` is created during the run, which confirms the tests never touch the file database.
  - **Build and formatting:** `dotnet build` 0 warnings; `dotnet format` clean.
  - **README:** §11 (integration tests, current state) and §12 ("all green" deliverable ticked).
- **Skill change:** none. The skill's instructions produced working tests on the first run. One thing noted: in EF Core 10, removing only `DbContextOptions<T>` still leaves the app's own `UseSqlite("Data Source=canteen.db")` configuration registered. It is harmless here, because the test's `UseSqlite(connection)` is applied last and wins, which the "no `canteen.db` created" check confirms.

### 6 · 2026-10-28 · `code-review`: the whole repository

- **Asked:** "Use the skill on this project." (Review `src/` and `tests/` of CampusCanteen, judged by its README and `CLAUDE.md`, and return the single findings table.)
- **Skill:** `code-review` (read-only: `Read`, `Grep`, `Glob`)
- **Result:**
  - **Checks:** the skill's Grep signals across all six categories:
    - `throw new` appears only in documented programming-error guards;
    - no unit of work or mutating call in a query handler, and no repository in an endpoint;
    - no system clock;
    - `Guid.NewGuid()` appears only for the `Version` token;
    - no `if`, loops or mocks in tests.
  - **Findings:** **0 Critical · 0 Major · 2 Minor**. Every row cites a line that was read.
    1. The `UpdateAsync` doc promises a conflict that `MenuItem` cannot detect.
    2. `TestClock` is copied in two test projects.
  - **Dropped after verification:** two candidates that could not be shown to be problems.
    - `CreatedAtRoute` using the `GetById` slice's route-name constant is a route name, not a call to another slice's handler.
    - `CanteenApiFactory` keeping the app's options configuration is harmless: no `canteen.db` file is created by the tests.
  - The table is in [`REVIEW.md`](REVIEW.md).
- **Skill change:** none. The output matched the format on the first run.

### 7 · 2026-10-28 · Review findings fixed through the skills

- **Asked:** "Fix the problems the table flagged." (Both findings, through the skills, not by hand.)
- **Skills:** `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`
- **Result:**
  - **Finding 1:** the `UpdateAsync` XML docs of `IMenuItemRepository` and `IDailyMenuRepository` were regenerated to say what the mapping detects. Dishes: deleted or name taken meanwhile, edits last-write-wins. Menus: a dish or slot changed or removed meanwhile. No code changed.
  - **Finding 2:** one `tests/Shared/TestClock.cs`, linked into both test projects; `ToCanteenClock()` moved into `Fakes/TestClockExtensions.cs`; both copies deleted. No test method changed.
  - **Checks:** `dotnet build` 0 warnings, `dotnet format` clean. **225/225 tests** pass. Coverage is still **100%** (665/665, 232/232, 146/146), so the committed report did not need regenerating.
  - **README:**
    - §8.2 layout;
    - §9.2: `MenuItem` is last-write-wins;
    - §11 `TestClock`;
    - §12 Sprint 2 deliverables ticked;
    - §13 (`REVIEW.md`, `tests/Shared/TestClock.cs`);
    - D14.
- **Skill change:** yes, in all three skills, because the earlier runs produced both problems (before/after 5).

### 8 · 2026-11-04 · All five skills: a Context section each, Sprint 3 scope

- **Asked:** "Update the existing skills first, keep PROMPTS logs, but make it a general file." (After: "our teacher recommended that we include a section in every skill about context so that Claude doesn't have to waste time and tokens trying to identify the context.")
- **Skill:** none ran; the five `SKILL.md` files were changed.
- **Result:**
  - **Every skill has a `## Context` section** right after its intro: the exact paths, the types and helpers that already exist (with their members), the README sections that hold the rules, and the folders not to open. Every *Done when* now says to update *Context* in the same change when the code makes it untrue.
  - **`cqrs`:** the Sprint 1 → 2 conversion parts are gone (the deleted `InMemoryUnitOfWork`, "rules that move into handlers in Sprint 2", the in-memory reason for checking first). Added: queries over a read interface (never `DbContext`), filters and paging (400 for a bad filter, 200 with an empty list), the order rules now in handlers (UC-04, R1, R2, R5, R6, R8, R11), Postman requests in the same change.
  - **`efcore-sqlite-repositories`:** re-scoped from "replace the in-memory repositories" to "implement and change persistence". Added read interfaces (`Ef<Name>Reader`, `AsNoTracking` + `Select`, paging in SQL, one daily-series query for the report and the forecast) and how a schema change is handed to M1.
  - **`unit-testing`, `integration-testing`:** the fakes, builders and helpers that exist are listed; fakes for read interfaces; query tests (empty range, paging, bad filter).
  - **`code-review`:** the classmate and `REVIEW.md` parts are gone; reviewing a teammate's PR or pulled commits is the main use; the checks (build, format, coverage, Newman) are named as the caller's job; Postman requests are part of *test quality*.
  - **`code-review`** also writes the sprint-end review into `REVIEW.md`, which becomes one entry per sprint.
  - **This file** is now the general log of skill changes and lessons (D26), not a Sprint 2 one.
- **Skill change:** yes, all five, for two reasons: the teacher's advice to give each skill its context, and the skills still describing the Sprint 2 migration, which is done.
- **How we use the skills from now on (D26):** for the important, repeated work only (slices, persistence, tests, reviews); small or one-off tasks are done directly, and code may be edited by hand. When a skill gives wrong output, the skill is fixed too and logged here.

### 9 · 2026-11-04 · `postman-newman`: new skill, and the collection brought up to it

- **Asked:** "What new skills should we create first?" → `postman-newman`; "yes, write it".
- **Skill:** `postman-newman` (new).
- **Why a skill:** every new slice needs Postman requests, and the rules lived only in the collection. They broke in #35/#36: the `Orders` folder ran before any menu existed, so every `PlaceOrder` got a 400 and still passed, because those requests had **no test script**; `orderId` was set by the MenuItems create script to a dish id, so the cancel request hit a 404. Nothing in a skill said "every request checks its status" or "a folder never reads another folder's variables".
- **Result:**
  - **The skill:** layout `<Resource>/<Slice>/<Verb> - <case> -> <status>`; a status check on every request and a code check on every error; ≥ 3 requests per slice plus one per error code, the unreachable ones named in the folder description; self-contained folders; run id, dates from the API and `{{$guid}}` students so a run never collides; how to edit the JSON safely; Newman twice on a fresh database.
  - **The collection, checked against it:**
    - `Orders` regrouped into `Setup` and one folder per slice, like the other resources; unknown ids unified to `…0099`;
    - **14 requests added** for codes no request checked, most from Sprint 2, when the rules moved into handlers: `MenuItem.DuplicateName` (create, update), `MenuItem.InUse`, `DailyMenu.UnknownMenuItem` and `MenuItem.Inactive` (publish, update), `DailyMenu.BelowReserved`, `DailyMenu.InUse`, `Order.StudentRequired`, `Order.MenuDateRequired`, `Order.MenuItemRequired`; state they need (a menu, an order, an inactive dish) is arranged in pre-requests;
    - codes a re-runnable suite cannot reach (`Concurrency.Conflict`, `DailyMenu.Locked`, `Order.CancelWindowClosed`, the pickup and no-show happy paths) are named in their folder descriptions.
  - **Newman:** 103 requests, **271/271 assertions**, twice in a row on one fresh database; each top-level folder also passes alone.
- **Lesson for later runs:** a request without a test script cannot fail. Check that every request has one before trusting a green Newman run.

### 10 · 2026-11-05 · `GetMyOrders`: the first query over a read interface

- **Asked:** "We can start now on the suggested things, like slices and rules." (`GetMyOrders`, README §7 row 16, UC-08.)
- **Skills:** `cqrs` → `efcore-sqlite-repositories` → `unit-testing` → `integration-testing` → `postman-newman`, in that order.
- **Result:** `IStudentOrdersReader` in the domain, `EfStudentOrdersReader` (one `AsNoTracking` projection, filter, order and page in SQLite), the slice under `Features/Orders/GetMyOrders/` on `/api/v1/students/{studentId}/orders`, 7 handler tests, 6 integration tests, 6 Postman requests. 299 tests, coverage 100%, Newman 289/289 twice. Paging and sorting recorded as D27.
- **What held up:** the read-interface rules added in entry 8 were enough on the first try: no `DbContext` in the handler, a fake reader for the handler tests, a projection straight into records, an empty page instead of a 404.
- **Lesson for later runs:** a paging test needs more rows than one page, and with a page of 20 that means 21 orders. `CanteenApiFactory` now takes app settings (`new CanteenApiFactory(("Canteen:OrdersPageSize", "2"))`), and the `integration-testing` *Context* says so. Use it whenever a test needs a smaller limit than production.

### 11 · 2026-11-05 · `GetDailyReport`: the kitchen's day, counted like the forecast

- **Asked:** "Start GetDailyReport." (UC-09, README §7 row 17.)
- **Skills:** `cqrs` → `efcore-sqlite-repositories` → `unit-testing` → `integration-testing` → `postman-newman`.
- **Result:** `IDailyReportReader` in the domain; `EfDailyReportReader` with two read-only projections (the menu's stock and slots, the demand summed per dish and status in SQLite); the D6 rule as one query, `Persistence/Queries/DemandQueries.CountedLines`, for the forecast to reuse; a new `Reports` resource with `GET /api/v1/reports/daily?date=`. 3 handler tests, 5 integration tests (every order status on one day, a menu without orders, 404, two 400s), a self-contained `Reports` Postman folder. 307 tests, coverage 100%, Newman 308/308 twice. Recorded as D28.
- **Note for later runs:** a projection that is queried further (here `Where` and `GroupBy` on the counted lines) is built as a member-init type, a class with `init` properties, because EF Core composes queries over member-init and anonymous types but not over values made by a constructor. This was chosen up front, not learned from a failure; the `efcore-sqlite-repositories` skill now states it.

### 12 · 2026-11-05 · The hard rule, proven: and a 500 the proof found

- **Asked:** "Start the hard rule proof." (README §9.3, Spike B.)
- **Skill:** `integration-testing`.
- **Result:**
  - `Persistence/EfUnitOfWorkConcurrencyTests`: 3 deterministic tests with two `DbContext`s (last portion, last slot place, the retry seeing `SoldOut`).
  - `PlaceOrderLoadTests`: 20 students, 5 portions, `Task.WhenAll`, 20 runs on each of two databases, through the new `ParallelCanteenApiFactory` (one connection per `DbContext`).
  - **A production fix:** `UseCanteenSqlite` turns SQLite connection pooling off (D29).
  - 350 tests; 15 full runs with no failure.
- **What went wrong, and the lessons for later runs:**
  - **The README's target was not true by design.** §9.3 asked for "exactly *k* × 201". With one retry (D1) a student can lose twice and get a 409 while portions remain. The test asserts what is guaranteed (never oversold, rows match the 201s, refusals are 409s), and §9.3 now says why. Assert invariants under concurrency, not one interleaving.
  - **A green run is not proof.** The load test passed 40/40 on its own. Run with the whole suite, it failed about 1 time in 10 with a **500**. Only repeated full-suite runs showed it. Run concurrency tests many times, and also alongside the rest of the suite.
  - **The first fix was wrong.** I guessed "a lock taken outside a command" and added a `busy_timeout` interceptor. It fixed the WAL case (80/80 runs passed) but the default journal still failed 2 runs in 12. Only after cutting the load host's logs to warnings, so they no longer slowed the run, did the real exception show: `SQLite Error 5: unable to delete/modify collation sequence due to active statements` in `SqliteConnection.Deactivate`, the reset of a **pooled** connection. Turning pooling off fixed it, and the interceptor was removed. Read the exception before writing a fix.
  - **WAL was dropped:** with pooling it failed more often (1 run in 20). The `efcore-sqlite-repositories` and `integration-testing` skills now say `UseCanteenSqlite` always, and how to test parallel requests.

### 13 · 2026-11-10 · Sprint 3 review fixed: a token on `Order`, one base for the test hosts

- **Asked:** "Pull the changes locally and fix the BE problems flagged last time." (`REVIEW.md`, Sprint 3, findings 1 and 2.)
- **Skills:** `efcore-sqlite-repositories` (the token), `integration-testing` (the two-`DbContext` test and the factory base).
- **Result:** `Order` gets a `Guid` shadow `Version`, stamped in `StampVersions()` with entries and slots; `IOrderRepository.UpdateAsync`'s doc says what it now detects. New test: one order read by two scopes, one cancels, the other picks it up; the second save is `Concurrency.Conflict` and the order stays `Cancelled`. With the token line removed the test fails, so it proves the fix. `CanteenApiFactoryBase` now holds what both hosts repeated. The empty `Features/Canteen/CanteenEndpoints.cs` (added by #45, mapped nowhere) is deleted. 351 tests, coverage 100% (876/876, 304/304), Newman 308/308 twice on a fresh database.
- **Skill change:**
  - `efcore-sqlite-repositories`, mapping rule 7: the token was listed as "on `DailyMenuEntry` and `PickupSlot`", so the `Order` mapping got none and nothing asked whether it needed one. The rule now gives the reason a token exists (counters a race can overshoot, **and** aggregates with a status state machine), names `Order`, and asks the question for every new aggregate. Before/after 6.
  - `integration-testing`: the *Context* and host sections describe `CanteenApiFactoryBase`, and a new factory derives from it instead of repeating it; the test count and the list of concurrency tests are updated.

### 14 · 2026-11-10 · `GetCanteenSettings` and pickup slots in time order

- **Asked:** "Update the BE" (slots came back unordered), and a teammate's note that testing after 10:00 means changing `Canteen:OrderCutoffLocal`, which the UI ignored: it hardcoded 10:00.
- **Skills:** `cqrs` → `unit-testing` → `integration-testing` → `postman-newman`.
- **Result:**
  - `GET /api/v1/canteen/settings` (D31): a query over `CanteenClock` only. `CanteenClock` exposes `TimeZoneId` and `OrderCutoffLocal`. The response has the time zone, the cutoff, the canteen's today and `todayOrdersClosed`.
  - `PickupSlotResponse.ListFrom` sorts a menu's slots by start in the five daily-menu responses.
  - Tests: 3 handler tests (the configured cutoff included), 3 integration tests (`200`, a cutoff from app settings, `405`), 1 integration test for slot order.
  - A `Canteen` Postman folder with 3 requests.
  - 358 tests, coverage 100% (882/882, 304/304); Newman 122 requests / 319 assertions twice, and the folder alone.
- **Skill change:** *Context* only (`cqrs`: the `Canteen` resource, the two clock properties, `ListFrom`; `integration-testing`: 18 slices, 107 tests; `unit-testing`: 18 handlers; `postman-newman`: five folders, the new counts).
- **Lesson:** `CA1861` rejects a constant array argument in a test (`new[] { 13, 12, 14 }`). Use a `static readonly` field. The analyzers apply to tests too.

### 15 · 2026-11-10 · `angular-frontend`: new skill, and the UI moved onto the API's clock

- **Asked:** "We need a new skill for FE."
- **Skill:** `angular-frontend`, new. Written from the code of #45 and #47 and the walkthrough's findings, before the change it guides (D26).
- **Result:**
  - `CanteenApiService`, and `canteen-time.ts` reduced to pure helpers over a `CanteenDay`.
  - The student menu, My orders, the confirmation and the publisher take today and the cutoff from `GET /api/v1/canteen/settings`. No `new Date()` or hardcoded `10:00` is left in `src/app`.
  - `npm run build` is clean.
- **Rules it fixes for later runs:**
  - The API decides, and the UI only hints from API data.
  - The clock comes from the API.
  - One typed service per resource, and models that mirror the API's records.
  - A page loads its own data when shown.
  - One banner at a time, and buttons disabled while their request runs.
  - Every refusal goes through `problemMessage`.
  - README §8.5 stays true.

### 16 · 2026-11-10 · `frontend-testing`: new skill, 67 specs and 3 end-to-end tests

- **Asked:** "We need FE tests … update the test skills to include the FE tests or, if it is better, create a separate FE testing skill."
- **Skill:** `frontend-testing`, new and separate. Its tools (Jasmine/Karma, Playwright, npm) and its rules (no server, a faked API clock, re-runnable flows on the real API) share nothing with the xUnit skills, so folding it into `unit-testing` or `integration-testing` would have blurred both.
- **Result:**
  - Karma + Jasmine in headless Chrome (`npm test`) and Playwright (`npm run e2e`, which starts the API on a fresh database with a `00:00` cutoff, and the dev server).
  - 67 specs in 14 files and 3 end-to-end tests: the student's order lifecycle, the closed day, and the publisher's flow. The end-to-end tests were green twice in a row on one database.
- **What went wrong, and the lessons for later runs:**
  - **The first run failed:** `Module not found: '@angular/platform-browser-dynamic/testing'`. The Angular test bootstrap needs that package at `@angular/core`'s version, and #45 never installed it. The skill now names it (before/after 7).
  - **A spec found a real bug.** After a refused cancel, My orders reloaded and the reload cleared the error, so the user never saw why the cancel failed. The fix: `loadOrders(false)` keeps the message after a cancel. Assert the message *after* the reload, not before it.
  - **Background servers outlived their shells.** Stopping the shell that ran `ng serve` left `node` running on `:4200`, twice. The skill's *Done when* and `CLAUDE.md` now say to check the ports and kill what still answers.
  - The thin HTTP services share one spec. The skill's layout now says so, rather than demanding one file per service.

### 17 · 2026-11-10 · Angular 19 → 22, and a late-cutoff launch profile

- **Asked:** "Start the Angular upgrade." (19 was out of support; D32.) Also the `http-late-cutoff` launch profile agreed earlier.
- **Skills:** `angular-frontend`, `frontend-testing` (the specs and end-to-end tests were the safety net at every step).
- **Result:**
  - `ng update` one major version at a time, 19 → 20 → 21 → 22. Build, 67 specs and 3 end-to-end tests green after each step.
  - Builders moved to `@angular/build`. TypeScript 6.0. Strict template checking on.
  - `npm audit`: 45 vulnerabilities (2 critical, 16 high) → 0, after moving Playwright from 1.52.0 to 1.64.1.
  - `npm ci` deprecation warnings: 7 → 4, all from Karma.
  - `launchSettings.json` gets an `http-late-cutoff` profile (cutoff 23:59). `http` stays the default.
- **What went wrong, and the lessons for later runs:**
  - **A migration produced a config that does not build.** Angular 22's migration added `strictTemplates: false` together with suppressed extended diagnostics, and the build failed with NG4003. Strict templates **on**, with nothing suppressed, built clean. Read every migration's diff and build before going on. Prefer turning a check on over suppressing it.
  - **Migrations keep old behaviour by pinning it:** `provideZoneChangeDetection()`, `ChangeDetectionStrategy.Eager` on every component, `withXhr()`. They are kept on purpose (D32), and a new component sets `Eager` too until the team decides otherwise.
  - **Leftovers to tidy:** an empty line and the old builder's framework in `karma.conf.cjs`, a lost final newline in `package.json`, odd line breaks in spec stubs.
  - **My own pin was the last vulnerability.** `@playwright/test` 1.52.0 (chosen in entry 16) carried a high-severity advisory. 1.64.1 was chosen over the 5-day-old 1.65.0: a release that has been out a while is safer.
  - **Testing the launch profiles:** the first API instance survived its kill, the second could not bind `:5080`, and both "profiles" answered 10:00 from the old process. Stop the API by its command line, check the port is free, then start the next one.
- **Skill change:**
  - `angular-frontend`: *Context* on Angular 22 (builder, zone, XHR, strict templates, Node). Rule 7 adds `ChangeDetectionStrategy.Eager`. Rule 13: audit at 0, Karma's warnings are known, and prefer a release that has been out a while. New rule 14: how to upgrade Angular, one major at a time, reading every migration's diff.
  - `frontend-testing`: *Context* on `@angular/build:karma` (legacy, Vitest offered, not migrated), `istanbul-lib-instrument`, Playwright 1.64.1 and why.

### 18 · 2026-11-10 · Karma → Vitest, and Angular's current defaults

- **Asked:** "Start the Vitest migration. We can also switch to Angular newer defaults." (D33.)
- **Skills:** `frontend-testing` (the runner), `angular-frontend` (the defaults).
- **Result:**
  - Angular's `migrate-karma-to-vitest` moved the `test` target to `@angular/build:unit-test`.
  - Specs run on Vitest 5.0.5 with jsdom 30.1.3: 67 specs in about 5 s, no browser. Coverage comes from `@vitest/coverage-v8`.
  - Karma, Jasmine and `@angular/platform-browser-dynamic` are removed. `npm ci` prints no deprecation warning, and `npm audit` reports 0.
  - The app is zoneless (`zone.js` removed) and OnPush (the `Eager` pins removed). HttpClient uses `fetch`, and the redundant `standalone: true` is gone.
  - The publisher page's form values and selected dishes became signals.
  - The 3 end-to-end tests pass on the zoneless build.
- **What went wrong, and the lessons for later runs:**
  - **The Jasmine → Vitest schematic reformatted whole files.** It re-indented 6 specs from 2 to 4 spaces to change 10 matchers. I reverted it and replaced `toBeTrue()`/`toBeFalse()` by hand. Read a schematic's diff, and keep only the real change.
  - **Vitest needs a DOM** for non-browser tests (`jsdom` or `happy-dom`), and the migration did not add one. The coverage flag is `--coverage` now, not `--code-coverage`, so `npm test` failed until the script was fixed.
  - **Versions:** the migration pulled Vitest 5.1.0 (8 days old) and jsdom 31.0.0 was 5 days old. Pinned 5.0.5 and 30.1.3, which have been out a few weeks.
  - **Specs cannot prove zoneless works.** They call `detectChanges()` by hand. Only the end-to-end tests show that the real app re-renders on its own. Under OnPush and zoneless, a plain field changed in a subscribe callback is never shown, so every value a template reads is now a signal.
- **Skill change:**
  - `frontend-testing`: *Context* on Vitest, jsdom, coverage and versions. New rules: Vitest matchers, not Jasmine's; zoneless specs call `detectChanges()` after every action.
  - `angular-frontend`: *Context* on zoneless, OnPush and `fetch`. Rule 7: no `standalone` or `changeDetection`. New rule 9: everything a template reads is a signal, and form values are writable signals bound with `[(ngModel)]`. The upgrade rule now also warns that schematics may reformat files.

### 19 · 2026-11-10 · The frontend in CI, and short artifact lifetimes

- **Asked:** "Start wiring the FE in CI. Can we do something about artifacts? … the capacity will fill … delete the artifacts we have now and set some rules … to make the retention time smaller."
- **Skill:** `frontend-testing` (what CI runs, and how to read a failed run's report).
- **Result:**
  - A second CI job, *Frontend build, specs, end to end*: `npm ci`, build, Vitest specs, then Playwright with its own API on a fresh database.
  - The 17 old `coverage-report` artifacts are deleted, and the repository's artifact and log retention went from 90 to 14 days.
  - `coverage-report` is now kept 7 days. `playwright-report` is uploaded only on failure and kept 5 days (D34).
- **Skill change:** `frontend-testing` *Context* gains a **CI** bullet: what the job runs, and where a failed run's report and traces are.

### 20 · 2026-11-10 · `ml-forecasting`: new skill, written before the code; the Train tool dropped

- **Asked:** "Start the ml-forecasting skill", then, on the stale-model question: "Remove the train idea so we work on fresh data, not on stale one."
- **Skill:** `ml-forecasting`, new. It was written from the brief's CampusCanteen section, README §8.3/§10, Spike A (D35) and the existing code (`DemandQueries.CountedLines`, `CanteenClock`), before any forecasting code exists (D26).
- **Result:** the skill. README updated for D36 (fit SSA per request; the Train tool, the model file and D9 dropped) and D37 (the `ForecastLogs` table, §10.8). No code yet.
- **What we learned before writing a line:**
  - The README's Train tool + `demand-model.zip` plan was ours, not the brief's. The brief's CampusCanteen section never asks for one; the idea came from its general architecture diagram and from CampusMarket's price model.
  - For a time-series model it is wrong: SSA forecasts the days after its training data, so a saved model labels old days as the next ones.
  - Check where a plan item comes from before building it.
- **Rules the skill fixes for later runs:**
  - Count the real series yourself, and fall back at 20 days or fewer. ML.NET checks only the parameter.
  - The only `catch` is around ML.NET (x64-only MKL).
  - The log is telemetry outside the unit of work, so the query stays read-only.
  - The Seed tool goes through the domain, so seeded data obeys every rule.
  - Dish names say SYNTHETIC.

### 21 · 2026-11-10 · Seed tool: SYNTHETIC history through the domain

- **Asked:** "Start the Seed tool."
- **Skill:** `ml-forecasting` (rule 16).
- **Result:**
  - `tools/CampusCanteen.Seed`: 26 weeks, seed 42. It wrote 129 working days, 43,789 orders and 183–492 counted portions a day, in about 2 minutes, all SYNTHETIC.
  - The same seed gave the same history in a second database.
  - It refuses a range that already has menus (exit 2) and bad arguments (exit 1).
  - The API's daily report reads the seeded days correctly: weekday shape, exam dip, holiday and weekends absent.
  - `Canteen:Holidays` gains Mon 1 June 2026, the real public holiday inside the range.
- **What went wrong, and the lesson:**
  - The first run stopped on 12 May with `Order.CancelWindowClosed`: an order placed in the last 5 minutes before 10:00 was "cancelled" 5 minutes later, after the cutoff.
  - The domain refused it, which is the reason the tool goes through the domain: invalid seeded data cannot be written.
  - Fix: cancel halfway between placing and the cutoff.
- **Skill change:** `ml-forecasting` rule 16 now says when to cancel, that a refused step stops the tool, and where the calendar comes from. *Context* lists the tool's files.

### 22 · 2026-11-10 · `GetDemandForecast` in baseline mode, and its log

- **Asked:** "Start GetDemandForecast."
- **Skills:** `ml-forecasting` → `efcore-sqlite-repositories` (series source, log table) → `cqrs` (the slice) → `unit-testing` → `integration-testing` → `postman-newman`.
- **Result:**
  - `CampusCanteen.Forecasting`: calendar, plan, series, baseline, fake, errors, log port.
  - Infrastructure: `EfDemandSeriesSource` and `EfForecastLog`, plus the `ForecastLogs` table.
  - Both routes; `Ai:Provider` `Baseline` | `Fake`.
  - Tests: 25 forecasting, 9 handler and 5 integration tests, and a Postman folder.
  - Totals: 397 tests, coverage 100% (now including Forecasting); Newman 127/334 twice; the Forecast folder green on a fresh and on a seeded database.
- **What went wrong, and the lessons for later runs:**
  - **The skill's series rule was wrong** (before/after 8). A smoke test on a 4-week seeded database, run after 10:00, forecast **0 portions** for next Tuesday: today had no menu, entered the history as 0, and the baseline repeated it. Run a forecast against seeded data at the time of day the bug needs; unit tests built from the rule cannot catch a wrong rule.
  - **The fake answered with no history.** It ignores the history, so with none it answered, and the response had no dates to show. The handler now refuses an empty series before any forecaster runs. Ask "what does each implementation do with no input?"
  - **`Forecasting` needs `Result`.** It now references `Domain`, which has no ASP.NET or EF Core, rather than defining a second result type (README §8.4).
- **Skill change:** `ml-forecasting` rules 2, 4 and 10 and its *Context*. *Context* also updated in `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing` and `postman-newman` (the last gains the rule for slices that depend on data and the clock).

### 23 · 2026-11-11 · Docs and skills brought back in line with the code

- **Asked:** "Fix all the problems you mentioned." (A read-through of the README, the skills and the logs, before the Sprint 4 review.)
- **Skill:** none ran; two `SKILL.md` files and the docs were corrected.
- **Result:**
  - `ml-forecasting` *Context* listed as "to create" four things that exist since #55 and said `Canteen:Holidays` was not bound. It now lists only `SsaDemandForecaster` and the Evaluate tool as Sprint 5 work, and says again that there is never a Train tool or a model file (D36: fresh data at every request).
  - `code-review` *Context* named "D1–D26"; it now points at every decision in §15, so it cannot go stale again.
  - README: D35 no longer names a missing model file as a fallback; §16 says the spike's saved model is not how the API works; §8.2 lists the nine skills, drops `data/synthetic/` (the Seed tool writes to the database, not CSVs) and marks `docs/adr/` and the Evaluate tool as Sprint 5; §13 says the same of the ADRs; §17 says which `Canteen` keys the code reads; the status badge no longer says "planning".
  - This log's skill table now says Vitest for `frontend-testing`.
  - `docs/PLACE-ORDER.md` is deleted: a guide outside the README repeated it and went stale. What only it said (the six 400 codes of the request check, the "dish exists and is active" step, the retry turning a same-student race into `Order.AlreadyExists`, `pickupStart` naming the slot) moved into UC-04 (README §6.3); the rest was already in §5, §7, §9 and the skills.
  - **ADRs for all 38 decisions** in `docs/adr/` (due since Sprint 1), numbered like the D-IDs and linked from §15, which is now their index (renamed "Decisions"). Writing them showed that two decisions were not what the code does: D3's hours and N = 20 are the publisher page's defaults, and D4's config flag is read by nothing (R11 is always on); both rows now say so. `CLAUDE.md` and `code-review` *Context* name the ADRs.
- **Lesson for later runs:** a *Context* that lists work "to create" goes stale the moment the work merges. When a change creates something a skill calls "to create", move it in the same PR (the *Done when* item exists for this; #55 missed it). And never pin a skill to a counter that grows (a decision range, a test count) when a pointer to the README will do.

### 24 · 2026-11-11 · The frontend CI job moved into the Playwright image

- **Asked:** "The action from the PR ran for about 10 minutes … and failed on installing playwright chromium", then "let's first fix the CI with option 3" (run the job in Microsoft's Playwright image).
- **Skill:** `frontend-testing` (its CI section).
- **Result:**
  - The log, not a guess, gave the cause: `npx playwright install --with-deps chromium` installs about ten packages from Ubuntu's mirrors, and the runners could not resolve them (`Temporary failure resolving 'archive.ubuntu.com'`). apt waited about 20 s per package, so the step failed after 11 minutes, twice; GitHub reported no incident, and the API job, which uses no apt, passed.
  - The job now runs in `mcr.microsoft.com/playwright:v1.64.1-resolute` and the install step is gone (D39, ADR-039). First run: image pulled in about 26 s, .NET, Node and the Europe/Bucharest zone fine inside it, 67 specs and 3 end-to-end tests green, the job in 2 minutes instead of 11.
- **Skill change:** `frontend-testing` *Context*: CI runs in the image and never adds `--with-deps` back; bumping `@playwright/test` bumps the image tag in the same PR.
- **Lesson for later runs:** a CI step that downloads from a third party fails PRs that never touched it. Prefer what the runner or a pinned image already holds, and read the failed step's log before re-running: one re-run 15 minutes later failed the same way.

### 25 · 2026-11-11 · Pickup settings from the API; a stale server that faked an end-to-end failure

- **Asked:** "Should the API read these settings or would it be better to remove them?" → read the pickup ones, remove `OneOrderPerStudentPerDay`; then "you can get to the settings part now".
- **Skills:** `cqrs` → `unit-testing` → `integration-testing` → `postman-newman` → `angular-frontend` → `frontend-testing`.
- **Result:**
  - `CanteenOptions` binds `PickupStartLocal`, `PickupEndLocal`, `PickupWindowMinutes`, `MaxOrdersPerWindow`, validated at startup (`HasWholePickupWindows`, ranges); a bad value stops the API with a clear message (checked by hand with a 25-minute window). `GetCanteenSettings` returns them; the unread `OneOrderPerStudentPerDay` key is gone (D3, D4 and their ADRs amended).
  - The publisher page builds its windows and default capacity from the response (`pickupWindows` in `canteen-time.ts`) and cannot publish before it loads; the 12-window constant is gone.
  - Tests: 1 handler, 6 options (a `[Theory]`), 1 integration, 3 Postman assertions, 5 specs. 405 backend tests, coverage 100 % (1055/1055, 358/358); Newman 127/337 twice and the `Canteen` folder alone; 72 specs; 3/3 end-to-end.
- **What went wrong, and the lesson for later runs:**
  - **All three end-to-end tests failed in under a second, with a 500 from `GET /api/v1/daily-menus`.** Not the change: the API started for Newman was still running on `:5080`, and its database had been deleted. My port check had said the port was free, because it grepped `netstat` for `LISTENING`, a word this machine's `netstat` does not print. Playwright reuses a server it finds outside CI, so it ran against the broken one. The API's own log (`address already in use` when a second one started) showed it. Check by process or with `curl`, and read the server's log before suspecting the test. `frontend-testing` *Done when* and `CLAUDE.md` now say so.
  - The Seed tool hardcodes the same 12 windows. They stay: they are part of its SYNTHETIC demand model (a lunch peak), and seeded menus carry their own slots (ADR-003).
- **Skill change:** `angular-frontend` rule 2 and *Context* (pickup values come from the settings, `pickupWindows`); `frontend-testing` *Done when* (how to check the ports) and *Context* (72 specs); *Context* counts in `cqrs`, `unit-testing`, `integration-testing`, `postman-newman`.

### 26 · 2026-11-11 · End-to-end runs no longer leave databases behind

- **Asked:** "Where exactly is the data from the database stored?", then "add the e2e cleanup and delete the old files".
- **Skill:** `frontend-testing`.
- **Result:** looking for `canteen.db` found seven `campus-canteen-e2e-<timestamp>.db` files in the temp folder, one per `npm run e2e`: `playwright.config.ts` created a fresh database each run and nothing deleted it. The path is now chosen once into `E2E_DATABASE` (workers load the config again, and `Date.now()` would differ), and `e2e/global-teardown.ts` deletes it with its journal files after the run. Checked: 3/3 end to end, no new file left, no warning; the seven old files deleted.
- **Skill change:** `frontend-testing` *Context* and layout: the teardown, and that a setting which creates a file needs the same cleanup.
- **Lesson for later runs:** a test setup that creates something outside the repository (a temp file, a process) needs its teardown in the same change; nothing else will ever remove it.

### 27 · 2026-11-11 · Seed tool: a pickup window overflowed, so windows are sized from the plan

- **Asked:** "Run the seed tool so I can inspect the data."
- **Skill:** `ml-forecasting` (rule 16).
- **Result:** the first run stopped on 19 Aug 2026 with `PickupSlot.Full`, after saving every day before it. The same command had passed the day before.
  - **Cause:** every window got one capacity, `orders / 6 + 5`, while the four lunch-peak windows each drew `orders / 8` on average: about 3 standard deviations of room, so over 4 peak windows × 129 days a run overflowed one now and then. A day later the range moved by a day, the same seed drew other numbers, and one window overflowed.
  - **Fix:** each order's window is chosen while planning the day (`PlannedOrder`), and each window's capacity is its planned bookings × 1.2 + 5, as the stock is sized. A booking can no longer find its window full.
  - Re-run on a fresh `canteen.db`: 129 working days, 43,796 orders (1,273 cancelled), 186–500 portions a day; checked in SQLite: no slot over capacity (tightest 9 of 16), 12 slots per menu, no negative stock. A second run into another file gave the same numbers. README §10.3 updated.
- **Skill change:** `ml-forecasting` rule 16 says how windows are sized and why.
- **Lesson for later runs:** a generator that passes once can still fail on another day: size every limit from what was actually planned, never from an average, and the tool's "stop on the first refused step" rule (which caught this) stays.

### 28 · 2026-11-11 · The demand forecast in the publisher workspace

- **Asked:** "Let's also hook up the AI forecaster in the UI."
- **Skills:** `angular-frontend` → `frontend-testing`.
- **Result:** `ForecastApiService` (`GET /api/v1/menu/forecast?days=5`), `DemandForecast` / `ForecastDay` models mirroring the API's records, a message for `Forecast.NotEnoughHistory`, and `DemandForecastComponent` in the publisher workspace: the next working days with portions and likely range, which forecaster answered and the history it read, the menu date being built marked. Display only: it fills in nothing (R10). The publisher page loads it with its other data. 10 new specs (82), and the publisher end-to-end flow checks the panel (on a fresh database the API has no history, so it accepts the message or the table). Checked against the seeded database: the real response matches the model (baseline, 129 days, 397 to 488 portions).
- **Skill change:** *Context* only: the forecast service and component (`angular-frontend`); 82 specs, the `forecast()` builder, and that a page loading several things answers every request in each spec's setup (`frontend-testing`).

### 29 · 2026-11-11 · The SSA forecaster: ML.NET in the API

- **Asked:** "How much of the AI part do we actually have?", then "can we start to build it now? What remains will be left for Sprint 5."
- **Skills:** `ml-forecasting` → `cqrs` (the provider) → `unit-testing` → `integration-testing`.
- **Result:** `Microsoft.ML` and `Microsoft.ML.TimeSeries` 5.0.1 in `CampusCanteen.Forecasting`; `SsaDemandForecaster` (`ssa-w10`, mode `ml`): `ForecastBySsa` fitted on the current series in every call (D36), window 10, series 60, train size = the history, 95 % interval; `NotEnoughHistory` at 20 days or fewer before ML.NET runs (D35); `Forecast.ModelUnavailable` when the native code cannot load. `Ai:Provider = MlNet`; the committed value stays `Baseline` until the Evaluate tool decides (§10.6). Tests: 8 forecasting (real ML.NET: it follows a SYNTHETIC weekly shape within 15 portions, points inside intervals, deterministic; the guard and the load failure through a seam), 2 integration (22 working days through the API with `MlNet`: `ml`, `ssa-w10`, intervals, stock unchanged, log row; one week: baseline answers, log reason `Forecast.NotEnoughHistory`). 415 tests, coverage 100 % (1096/1096, 360/360).
- **Skill change** (before/after 9): rule 6 said one `MLContext` per instance, and the example kept it in a field and caught `InvalidOperationException`. The forecaster is a DI singleton, so that `MLContext` would be shared by concurrent requests, and catching `InvalidOperationException` would turn a real ML.NET bug into a silent fallback. Now: a new seeded `MLContext` per call, only native-load exceptions caught, the ML.NET call behind a delegate a test can replace (no coverage exclusion). Rule 9: the committed provider follows the evaluation. *Context* lists what exists.
- **Lesson for later runs:** check a skill's example against how the code is wired (a singleton here) before copying it.

### 30 · 2026-11-11 · SSA on Linux: the OpenMP runtime ML.NET does not ship

- **Asked:** after CI failed on Linux: "Go with option 3" (a container), then, after the check below, "go with the NuGet route".
- **Skill:** `ml-forecasting`.
- **Result:** the first CI run with real ML.NET tests (#62) failed four forecasting tests on the Ubuntu runner with `Forecast.ModelUnavailable` (the `MlNet` integration test fell back to the baseline as designed). Reading the ELF headers, not guessing, gave the cause: `libMklImports.so` needs `libiomp5.so` (Intel OpenMP), which ML.NET ships only for Windows, and its `RPATH` is `$ORIGIN`. A container was the chosen option, but no public image has the .NET 10 SDK and `libiomp5.so`, so it would have needed apt again or an image of our own; Intel's NuGet package `intelopenmp.devel.linux` has the file. `CampusCanteen.Forecasting` now copies it, with its licence, next to `libMklImports.so` in every output (D40, ADR-040, `THIRD-PARTY-NOTICES.md`; README §16 and risk 12 corrected).
- **Skill change:** *Context* (Spike A): Linux also needs `libiomp5.so`, where it comes from, never remove the copy, and how to diagnose a native load failure.
- **Lessons for later runs:**
  - A platform claim from a spike on one OS is not a result for another: Spike A ran on Windows only, and §16 said "Linux x64 is confirmed when the forecaster's tests first run in CI". They ran, and it was not.
  - A graceful fallback hides a broken dependency: the API answered, only the tests that asserted SSA itself noticed. Keep at least one test that fails when the model does not run.
  - Before building the option the user picked, check it can be built: here the container route had no image to use.

### 31 · 2026-11-11 · The Evaluate tool: SSA loses to the baseline, run 1

- **Asked:** "Commit and open the PR, then build the Evaluate tool."
- **Skill:** `ml-forecasting` (rule 17).
- **Result:** `tools/CampusCanteen.Evaluate` (`EvaluateOptions`, `Backtest`, `Report`): the API's own series (D6, D38) and forecasters, a rolling-origin backtest by calendar week, forecasts rounded as the API answers, MAE by week, overall and per weekday, a verdict, SYNTHETIC label. Read-only, about 3 s. **Run 1** on the seed-42 history: `ssa-w10` MAE **39.5** vs `seasonal-naive` **17.4** over 27 days; SSA worst on Monday (64.0) and Friday (82.2). The API keeps `Ai:Provider = Baseline`. README §10.4 (Spike A's "window 10 follows the pattern" does not hold on this data), §10.6 (run 1), §8.2, §12, §17, §18.
- **Skill change:** rule 17 says how the backtest groups weeks (calendar weeks, holiday or unfinished weeks shorter), rounds like the API and labels data; *Context* lists the tool.
- **Lesson for later runs:** a spike's parameters are a starting point, not a result: measure them on the data the API will serve before trusting them. Here the measurement contradicted Spike A within a day of the model existing.

### 32 · 2026-11-11 · `frontend-design`: Anthropic's skill installed, and a critique of our UI

- **Asked:** "Install the anthropic FE/UI skill and use it to check our FE."
- **Skill:** `frontend-design` (third-party, new). Read in full before installing: guidance only, no scripts; Apache 2.0. Installed in the project (M1's choice over user-level or the `example-skills` plugin), copied byte for byte from `anthropics/skills` at `41bbe19d1a1a` with its `LICENSE.txt`.
- **Result:** a critique of the student and publisher workspaces from screenshots of every screen (a copy of the seeded database, real Chrome at 1600 × 1000) and the design tokens in code. Main findings: the UI is close to the skill's list of generated-design defaults (15 all-caps tracked eyebrows, one radius and shadow on every card, gradient washes, middle-dot meta strings, `→` on buttons, generic marketing copy); Inter is declared but never loaded; no visible keyboard focus in 6 of 8 components; ragged card heights; one date input drives both publishing and the report; the forecast sits apart from the portions it is meant to inform. The full list is in the reply that ran it; nothing was changed yet.
- **Skill change:** none (a vendor copy is never edited). README §8.2 and §13 list it.
- **Lesson for later runs:** a design critique needs pictures: the screenshots showed problems the code alone does not (ragged cards, the same emoji for every main dish, a US-format date next to "Thu 12 Nov").

### 33 · 2026-11-11 · Sprint 4 review: one Minor finding, fixed through the skill

- **Asked:** "Run the Sprint 4 code review", then "fix all problems flagged and log them like the fixed problems found in Sprint 3".
- **Skills:** `code-review` (the review, written to `REVIEW.md`), then `ml-forecasting` (the fix).
- **Result:** the review of `main` at `ce6cbd8` (CI run 43086934117: build 0 warnings, 415/415 tests, coverage 100 %, Newman 127/337 twice, 82 specs, 3/3 end to end) found **0 Critical · 0 Major · 1 Minor**: `SsaDemandForecaster.cs:60` called its catch "the only catch in the module", while `HostInfo.CpuName` in the same project catches too. Checked clean: every `throw` a documented guard, every `catch` deliberate, no system clock in `src/`, no unit of work in a query, no logic in tests, every test name `Given_When_Then`, every one of the 119 Postman requests with its own test script, no `HttpClient` outside the frontend's services, no browser clock, every refusal through `problemMessage`.
- **Fix:** the comment names both catches; 415/415 tests, coverage unchanged.
- **Skill change:** `ml-forecasting` rule 6, which the comment had copied (before/after 10). The review named the gap after its table, as the `code-review` skill asks.

### 34 · 2026-11-11 · The UI redesigned with `frontend-design`: Corporate Memphis on a tray

- **Asked:** "Fix the problems and give the page a distinguished, modern, but not generic look. We can take inspiration from the 'corporate art style'", built in Sprint 4; then "go ahead and build it as planned".
- **Skills:** `frontend-design` (the two passes: a design plan checked against the brief and the generic defaults, shown to M1 and approved, then the build), `angular-frontend`, `frontend-testing`.
- **Result** (D41, ADR-041, README §8.5):
  - **Tokens:** six named colours (`tile`, `ink`, `tray`, `mint`, `mustard`, `tomato`), Bricolage Grotesque and Instrument Sans bundled from `@fontsource-variable` (OFL; `Inter` had been declared but never loaded), ink outlines instead of soft shadows, radii by role, sentence case.
  - **The bold element:** the cart as a cobalt meal ticket with a perforated edge and the pickup time set large, reused for the confirmation and My orders; one flat illustration (`cc-hero-art`); a picture per dish (`cc-dish-art`).
  - **The critique's fixes:** the day report's own date; the forecast as bars in the publish panel, with what the day's total means per selected dish; equal card heights; one date format in the app's text; an empty price field; no *Refresh orders*; the range only when there is one; a visible keyboard focus everywhere; plain wording.
  - **Checks:** build clean; 92 specs (10 new: the art, the report's own date, the forecast hint); 3/3 end to end; screenshots on a copy of the seeded database, before and after, which caught two more flaws (letterboxed dish pictures, a forecast date wrapping and lifting its bar) fixed before the PR.
- **What went wrong, and the lessons for later runs:**
  - **An end-to-end locator matched the old casing:** `/Workspace/` stopped matching "Student workspace" once labels became sentence case, and the flow timed out after 60 s. Locate by a case-insensitive pattern, or by role and label, never by a word's casing.
  - **One `input[type=date]` became two** (menu date, report date): the end-to-end test now finds each by its label. Locate form fields by label from the start.
  - **Look at the screenshots, not only the tests:** both visual flaws passed every spec.
- **Skill change:** `angular-frontend` *Context* (the D41 tokens and fonts, `shared/` art) and rule 13, now the design's rules (tokens only, outlines not shadows, radii by role, sentence case, `tomato` for states, global CSS only in `styles.css`, focus and `aria-pressed`); `frontend-testing` *Context* (92 specs, the art's specs).

### 35 · 2026-11-11 · Sprint 4 re-review after the redesign: one Minor finding, fixed through the skill

- **Asked:** "Rerun the Sprint 4 review", after the frontend redesign (#66) reopened the sprint; then make the required changes.
- **Skills:** `code-review` (a second Sprint 4 entry in `REVIEW.md`; the first stays as it is), then `frontend-testing` (the fix).
- **Result:** `main` at `a1a7572` (CI run 43101689670: build 0 warnings, 415/415 tests, coverage 100 %, Newman 127/337 twice, 92 specs, 3/3 end to end). **0 Critical · 0 Major · 1 Minor:** the meal ticket's chosen-window block (`cart-panel.component.ts:59`: the start set large, "until" its end, the total, the "every window full" fallback) had no spec. Checked clean against the design rules too: no token left from the old theme (a removed Tailwind class fails silently), no `uppercase`, `→`, `·`, inline style or monospace, every raw colour inside SVG art.
- **Fix:** two specs in `cart-panel.component.spec.ts`; 94/94.
- **Skill change:** `frontend-testing` *Done when* (before/after 11).

### 36 · 2026-11-23 · `impeccable` and `ux-designer` installed for the UI overhaul

- **Asked:** "I would like to overhaul the UI/UX again, this time even more serious than the last one … I have some GitHub repos for you to check so we can get some proper skills": `pbakaus/impeccable`, `VoltAgent/awesome-design-md`, `szilu/ux-designer-skill`. M1 chose: vendor them if the licence allows, and impeccable as guidance only.
- **Skills:** two third-party skills, new, both vendor copies (never edited, updated only by copying a newer upstream version), each with its licence:
  - **`impeccable`** (Apache 2.0, `pbakaus/impeccable` at `b49177d32788`, v4.10.0): `SKILL.md` and `reference/` from its `.claude/skills/impeccable/`, byte for byte, with the repository's `LICENSE` (as `LICENSE.txt`) and `NOTICE.md`. **Its `scripts/` folder is left out on purpose:** the launcher there downloads and runs a native binary from the project's GitHub releases, and can install a hook that runs after every UI edit. Without it the skill takes its own *Launcher unavailable* path (it reads `PRODUCT.md` and `DESIGN.md` directly), so commands that need the engine (`detect`, `shot`, `live`, `hooks`, `doctor --fix`, the sign-in) are not used; Playwright takes the screenshots.
  - **`ux-designer`** (MIT, `szilu/ux-designer-skill` at `342ccb82d01f`): `SKILL.md` and `references/`, byte for byte, with its `LICENSE` (as `LICENSE.txt`). Guidance only, no scripts.
  - **`awesome-design-md` is not installed:** it is not a skill but 84 `DESIGN.md` files copied from real brands' sites, and building on one would copy that brand's look. What we take from it is the format: the overhaul writes our own `DESIGN.md`.
- **How they were checked:** both `SKILL.md` files read in full; all the reference files (about 1 MB) scanned for shell commands, downloads, settings or hook changes and instructions aimed at the agent. The only ones found are impeccable's engine commands, which cannot run without `scripts/`.
- **Skill change:** none (vendor copies). README §8.2 and §13 list them; `angular-frontend` still sets our UI's rules, and where any of them disagrees, the brief and the README win.

### 37 · 2026-11-23 · Schema migrations replace `EnsureCreated` (Sprint 5 B0)

- **Asked:** "start with B0" (step B0 of `docs/plans/sprint-5-ui-overhaul-and-accounts.md`, Sprint 5 item 5).
- **Skills:** `efcore-sqlite-repositories`, `integration-testing`.
- **Result:** `MigrateDatabase()` (`Database.Migrate()`) replaces `EnsureDatabaseCreated()` in the API and the Seed tool; `Microsoft.EntityFrameworkCore.Design` 10.0.12 in the API (design time only); `dotnet-ef` 10.0.12 as a local tool. M1 ran `dotnet ef migrations add Initial` personally. `dotnet build` 0 warnings · 415/415 tests · coverage 100 % (360/360 branches) · Newman 127 requests / 337 assertions, twice, on a fresh database created by the migration.
- **Skill change:** both skills' *Context* now describe migrations (where they live, the command for M1, that a model change without its migration fails the tests). One lesson added to `efcore-sqlite-repositories`, because the first build after M1's migration failed:

  ```text
  20261123214309_Initial.cs(6,11):   error IDE0161: Convert to file-scoped namespace
  20261123214309_Initial.cs(196,26): error CA1861: Prefer 'static readonly' fields over constant array arguments
  ```

  `dotnet ef` writes `// <auto-generated />` only on the `.Designer.cs` and the snapshot, not on the migration itself, so our warnings-as-errors analyzers checked it. **After:** `.editorconfig` marks `src/CampusCanteen.Infrastructure/Persistence/Migrations/*.cs` as `generated_code = true`, and the skill says a migration is never hand-edited to satisfy an analyzer. **Re-run:** 0 warnings, 0 errors.

### 38 · 2026-11-24 · Accounts: register, sign in, sign out, me (Sprint 5 B1)

- **Asked:** "start B1" (step B1 of `docs/plans/sprint-5-ui-overhaul-and-accounts.md`). M1 chose the mechanism when asked: an HTTP-only cookie, staff passwords in `appsettings.Development.json`, register with email, name and password, any valid email (ADR-042).
- **Skills:** `cqrs` (the `Account` aggregate, `RegisterStudent`, `SeedAccounts`, `SignIn`, `SignOut`, `GetMe`), `efcore-sqlite-repositories` (`Accounts` table, `EfAccountRepository`), `unit-testing`, `integration-testing`, `postman-newman` (folders `Accounts` and `Auth`). M1 ran `dotnet ef migrations add Accounts`.
- **Result:** `dotnet build` 0 warnings · 488/488 tests (73 new: 34 domain, 19 handler, 20 integration) · coverage 100 % (1226/1226 lines, 422/422 branches) · Newman 148 requests / 392 assertions, 0 failures, twice on one fresh database; `Accounts` and `Auth` each green alone; a seeded manager signs in on the running API.
- **Skill change:** every skill's *Context* now lists what B1 added. One lesson for `cqrs`, from the first build:

  ```text
  SignOutEndpoint.cs(16,36): error ASP0016: The method used to create a RequestDelegate returns Task<NoContent>.
  RequestDelegate discards this value.
  ```

  A handler method whose only parameter is `HttpContext` binds as a `RequestDelegate`, so the 204 would have been dropped. **After:** rule 7 says to map such a method as `(Delegate)HandleAsync`, and names the two endpoint shapes D42 brings (`SignIn` issues the cookie after the handler succeeds; `SignOut` has no handler). **Re-run:** 0 warnings, and the integration test sees the 204.

### 39 · 2026-11-24 · Roles on every route (Sprint 5 B2)

- **Asked:** "let's start working on B2". M1 chose, when asked: `GET /api/v1/me/orders`; counter staff read only dishes and menus besides their own routes; the administrator only reads until B4; another student's order is a 404; and the frontend's minimum in the same PR, so CI's end-to-end job stays green although the UI has no sign-in page yet.
- **Skills:** `cqrs` (the policies, the three Orders slices), `unit-testing`, `integration-testing` (role clients, `RouteAuthorizationTests`), `postman-newman` (sign-in per folder, the `Authorization` folder), `angular-frontend` and `frontend-testing` (no `studentId`, `/me/orders`, `StudentIdentity` removed, e2e tests signed in through the API).
- **Result:** `dotnet build` 0 warnings · 596/596 tests (242 integration: +107, of them 104 for the route × role matrix) · coverage 100 % (1229/1229 lines, 424/424 branches) · Newman 195 requests / 476 assertions, 0 failures, twice on one fresh database; every changed folder green alone · frontend build clean, 92/92 specs, 3/3 end to end.
- **Skill change:** every skill's *Context* now says what B2 changed. Three lessons went into the skills:
  1. `integration-testing`: moving a class to `IAsyncLifetime` (to sign in before each test) and dropping `IDisposable` failed the build on all 19 classes:

     ```text
     error CA1001: Type 'CreateMenuItemEndpointTests' owns disposable field(s) '_factory' but is not disposable
     ```

     **After:** a class signs in in `InitializeAsync` and stays `IDisposable` for the factory. Also from this run: the 22-working-day forecast test moved the clock 33 days and got a 401, because the cookie's 14 days run on the same `TimeProvider`. **After:** the skill says to sign in again after such a jump (and `GetMe` now has a test for the expiry).
  2. `postman-newman`: with one signed-in student per folder, R11 answers first: a student who already ordered gets `Order.AlreadyExists` before any stock or slot check, so "sold out" and "slot full" requests would have changed code. **After:** the skill says such requests run as a new student with no order that day, and shows the sign-in request to copy.
  3. `cqrs`: every new route gets its access in the same change (a policy in its `Map` or `AllowAnonymous()`, a row in README §7 *Who may call it* and in `RouteAuthorizationTests`), and the signed-in account is passed as `request.ToCommand(user.AccountId())`, never bound from the route or body.

### 40 · 2026-11-24 · Design tokens, themes and base components (Sprint 5 A1)

- **Asked:** "start A1".
- **Skills:** `impeccable` (guidance only: `craft-floor.md`, `colorize.md`, `typeset.md`, the direction contract in `.impeccable/surfaces/app.md`), `ux-designer`, `angular-frontend`, `frontend-testing`.
- **Result:** the D43 tokens in `styles.css`, light and dark, and `tailwind.config.js` replacing Tailwind's palette, radii and shadows; Archivo and Public Sans; `shared/ui/` button, field, chip, pan, window slot; `ThemeStore`; every page re-skinned with its layout kept; `cc-hero-art` and `cc-dish-art` removed · `npm run build` clean · 173/173 specs (55 of them the tokens' contrast) · statements 98 %, branches 89 % · 3/3 end to end, twice on one database · screenshots of every page at 360, 768 and 1440, light and dark, looked at · `npm audit` 0.
- **Skill change:** `angular-frontend` *Context* and rule 13 rewritten for D43 (tokens only, the base components first, food colours for food and state colours for state, every number in `font-display`, nothing below `text-sm`, a new colour gets its contrast pair; the example page used raw Tailwind colours, now the tokens and `ccButton`). `frontend-testing` *Context*: the new specs and the contrast check. Two lessons:
  1. Contrast was checked with a script before any page changed: light saffron failed 3:1 on the sunken track (2.69) and was darkened to `#9E6812`. The check is now a spec that reads `styles.css`, so a later colour change cannot skip it.
  2. The screenshots caught two things no spec could: Atkinson Hyperlegible Next always slashes its zero ("RON 7.00", "10:00"), and the forecast's day labels ran together once raised from 11 to 14 px. The body face became Public Sans and the labels moved to the condensed display face. **After:** rule 13 says every number is in `font-display`.

### 41 · 2026-11-24 · Routed shell, role areas and navigation (Sprint 5 A2)

- **Asked:** "start A2".
- **Skills:** `angular-frontend`, `frontend-testing`; `ux-designer` and `impeccable` as guidance (navigation, phone layouts, `craft-floor.md`).
- **Result:** `@angular/router` with lazy pages and a page map per role (README §8.5 *Pages and areas*); the student shell (bottom bar of four on a phone) and the staff shell (rail, a *Menu* drawer below 1024 px); the area and theme switches replace the header, which is gone; Me, the ticket page and `/orders/:id`; the cart kept across pages; `min-width` dropped · `npm run build` clean · 207/207 specs · statements 98 %, branches 87 % · end to end 11/11 (6 tests; desktop and phone projects) · screenshots of every touched page at 360, 768 and 1440, light and dark, looked at.
- **Skill change:** `angular-frontend` *Context* (router, routes, shells, phone first) and rule 8 (pages are lazy routes with params as inputs; navigation is a link; the current place marked; every route titled and listed). `frontend-testing` *Context* (route specs with `RouterTestingHarness`, `e2e/support/nav.ts`, the two projects). Three lessons:
  1. Two-level URLs (`/manage/menus`) loaded a blank page: `index.html` had no `<base href="/">`, harmless while the app had one URL. Only the end-to-end run caught it (the specs never load `index.html`); *Context* now says so.
  2. The screenshots caught what the tests could not: the top bar overflowed at 768 px and the status wrapped at 360 px. The date now shows from `xl`, the mark alone on a phone.
  3. A cutoff countdown needs the current time, which the settings response does not give, and the UI may not read the browser's clock (D31). The bar names the cutoff instead; the countdown is left to A3 with a backend change.

### 42 · 2026-11-24 · Sign-in and register pages, guards (Sprint 5 B3)

- **Asked:** "start B3". M1 chose, when asked how many sign-in pages: "one page for students, one for admins, and one for everyone else" (ADR-042 *Sign-in pages*).
- **Skills:** `angular-frontend`, `frontend-testing`; `ux-designer` (forms: labels, `autocomplete`, errors under their field) and `impeccable` (`craft-floor.md`) as guidance.
- **Result:** `/sign-in`, `/staff/sign-in`, `/admin/sign-in` (one page component) and `/register`; `areaGuard` per area, `signedOutGuard`, the 401 interceptor, `SessionStore`, the account card with *Sign out* in Me and the staff rail; the area switch deleted · `npm run build` clean · 295/295 specs in 26 files · statements 98 %, branches 89 % · end to end 17/17 (9 tests, new `accounts.e2e.ts`), twice on one database · screenshots of the four pages, Me and the staff rail at 360, 768 and 1440, light and dark, looked at.
- **Skill change:** `angular-frontend` *Context* (the two services, `SessionStore`, `core/auth/access.ts`, the auth pages, the account card) and rule 3; `frontend-testing` *Context* (`account()`, `e2e/support/auth.ts`, guarded routes in specs) and rule 11 (the page signs in through the pages, never `page.request`). Three lessons:
  1. The first spec run failed five tests with the fallback message instead of the code's:

     ```text
     AssertionError: expected ' Signing in did not work. Try again. ' to contain 'That email and password do not match …'
     ```

     The new specs passed `problem(code, status)` straight to `flush`, but it returns `{ body, init }`, so the response had no `code`. **After:** *Context* says how to answer with it (`flush(p.body, p.init)`).
  2. Rule 3 asked for a UI message for every new code, which for `Account.PasswordTooShort` would have hardcoded R15's 8 in the UI, though the API's detail already names the limit. **After:** rule 3 lets such a code keep the API's detail, with a comment saying why.
  3. On a phone, tapping the page already open in the staff drawer left the drawer covering the page: the shell closed it on `NavigationEnd`, and the same URL makes none. Only the phone end-to-end run caught it (the old test always moved to another page). **After:** every rail link closes the drawer, with a spec for the current page.

### 43 · 2026-11-24 · The administrator: TOTP and staff accounts (Sprint 5 B4a)

- **Asked:** "start B4". M1 chose, when asked: a **TOTP** code as the administrator's extra sign-in data, the administrator managing **staff accounts only**, a deactivated account's session **ending at its next request**, and B4 **split** into B4a (API) and B4b (pages). M1 created the migration `AdminAccounts`.
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`, `angular-frontend`, `frontend-testing`.
- **Result:** R17 (`TotpCodes`, hand-written RFC 6238 on `TimeProvider`; `SignIn` takes `code`, `Account.CodeRequired`), R18 (`GetStaffAccounts`, `CreateStaffAccount`, `UpdateStaffAccount` under `/api/v1/accounts/staff`, policy `Administrator`; `SessionCheck` on the cookie's `OnValidatePrincipal`); `Account.IsActive`, `TotpSecret`, `ParseStaffRole`, `ChangeStaff`. The frontend's minimum moved in from B4b so CI's end-to-end job stays green (as B2 did): the code field on `/admin/sign-in`, `Account.CodeRequired` on another page pointing to it, `e2e/support/totp.ts`. · `dotnet build` 0 warnings · 710/710 tests (277 integration), coverage 100 % (1328/1328, 486/486) · Newman 216 requests / 540 assertions twice on one database, Accounts, Auth and Authorization each alone on a fresh one · 300/300 specs · end to end 17/17 twice on one database.
- **Skill change:** every touched skill's *Context*; `efcore-sqlite-repositories` rule 9 and `postman-newman` rule 10, from two lessons:
  1. `IsActive` got `HasDefaultValue(true)` so the migration keeps existing accounts active, first with `HasSentinel(true)` against the known trap (an inserted `false` dropped for the default). The integration tests then failed 16 of 20 load-test runs on a file database, in the arrangement, not the ordering:

     ```text
     Microsoft.Data.Sqlite.SqliteException : SQLite Error 5: 'database is locked'.
        at CanteenApiFactoryBase.AddAccountAsync(String email, AccountRole role)
     ```

     A store-generated column makes every insert `INSERT … RETURNING`, and 20 of them in parallel failed at once instead of waiting out the 30 s busy timeout. **After:** `.HasDefaultValue(true).ValueGeneratedNever()`; the rule says a default never makes a value store-generated. Re-run: 277/277, the 40 load runs included.
  2. The collection-level pre-request that computes `{{adminCode}}` declared `const CryptoJS = require('crypto-js')`, and the first Newman run failed 40 assertions with `SyntaxError: Identifier 'CryptoJS' has already been declared`: the collection's script shares one scope with each request's and with the sandbox's globals. **After:** the script runs in its own function; the rule says so for every collection- or folder-level script. Re-run: 0 failed, twice.
- **Also changed by design:** `GET /me` for an account deleted after signing in is now 401 `Auth.SignInRequired` (the session ends, R18), not 404; its test was updated. Replay protection for the codes is left out on purpose (ADR-042 *Administrator*).

### 44 · 2026-11-24 · The administrator's staff accounts page (Sprint 5 B4b)

- **Asked:** "start B4b".
- **Skills:** `angular-frontend`, `frontend-testing`; `ux-designer` (`21-data-tables.md`: semantic table, card reflow instead of sideways scrolling, row actions by keyboard; `07-forms-and-inputs.md`) and `impeccable` (`craft-floor.md`: no modal for a task that needs no interruption, every state) as guidance.
- **Result:** `/admin` is `StaffAccountsPageComponent` (the rail's link *Staff accounts*): the add form, the list with a role switch and *Deactivate* / *Reactivate* per account, no confirmation (undone in the same row); `AccountsApiService` staff methods; page-specific messages for `Account.EmailTaken` and `Account.NotFound` · `npm run build` clean · 322/322 specs in 27 files (19 new for the page, 3 for the service) · statements 98 %, branches 90 % · end to end 19/19 (10 tests, new `admin.e2e.ts`: sign in with the code, add a counter staff account, make it manager, deactivate it, refused at `/staff/sign-in`), twice on one database · screenshots of `/admin` and `/admin/sign-in` at 360, 768 and 1440, light and dark, looked at.
- **Skill change:** both skills' *Context*; `angular-frontend` rule 13 and `frontend-testing` *Context* (screenshots), from three lessons:
  1. The first screenshots showed the sign-in page faintly behind the staff page: the shot caught a View Transition frame. **After:** screenshots are taken with `reducedMotion: 'reduce'`, which the app honours by skipping transitions; the way to take them (a temporary Playwright spec, no `tsx`, which is not installed) is in *Context*.
  2. A five-column table at 768 px broke every email mid-word, and at 1440 px the two row actions wrapped onto two lines. **After:** name and email share one cell, role, status and actions do not wrap, and the table starts at `xl`; below it each account is a card, two per row from 768 px. Rule 13 now says a table is a table only where its columns fit.
  3. The authenticator code field (B4a) rendered in the browser's monospace, though the rule says every number uses the display face. **After:** the field has `font-display` (computed font checked: Archivo), and rule 13 names numbers typed into a field.

### 45 · 2026-11-24 · Student pages on the serving line (Sprint 5 A3)

- **Asked:** "start A3". M1 chose, when asked how the countdown gets the time: "Add `now` to settings" (ADR-031 *Addendum*).
- **Skills:** `cqrs`, `unit-testing`, `integration-testing`, `postman-newman` (the `nowLocal` field), `angular-frontend`, `frontend-testing`; `impeccable` (`craft-floor.md`) and `ux-designer` as guidance.
- **Result:** `nowLocal` in `GET /api/v1/canteen/settings`; `CanteenClockStore` and the countdown in the top bar and the ticket; the menu as the serving line (pans grouped by category, `?day=`), the ticket as the desktop side panel and the `/ticket` page below 1024 px, the week page. Backend 711 tests, Newman 216 requests / 541 assertions twice; 380 specs in 30 files; end to end 11 tests = 21 runs, twice on one database.
- **Skill change:** every touched skill's *Context*; `angular-frontend` rules 2 and 3 and `frontend-testing` *Context* (screenshots), from three lessons:
  1. Two of the UI's error messages named the cutoff (`Order.OrdersClosed`: "Ordering for this day closed at 10:00."), though D31 makes it configurable; no spec could catch it, since the messages are constants. **After:** rule 3 says a message never names a value the API configures.
  2. The first screenshot run timed out on an empty ticket: it opened `/ticket` with `page.goto`, which loads the app again and empties the in-memory cart. **After:** screenshots move by links (`goTo`).
  3. The retaken tablet ticket shot showed "Loading the pickup windows…": the wait `getByText('Pickup window')` matched it as a substring. **After:** waits on content use `exact: true`.
- **Also found by the screenshots:** at 768 px the long countdown ("Order today by 23:59, 5 h 45 min left") pushed the top bar past the viewport, as the date did in A2 (entry 41); the long form now starts at 1280 px.

### 46 · 2026-11-24 · Manager pages (Sprint 5 A4)

- **Asked:** "start A4".
- **Skills:** `angular-frontend`, `frontend-testing`; `impeccable` (`craft-floor.md`, `operate.md`, `layout.md`), `ux-designer` and `dataviz` (the forecast chart) as guidance.
- **Result:** `features/manage/` (Today, Menus, Dishes, Forecast, Reports) replaces the one publisher page; `MenuItemsApiService.getAll`, `update`, `delete`; no backend change. 428 specs in 35 files (statements 98 %, branches 91 %); end to end 12 tests = 24 runs on desktop, phone and a new tablet project, twice on one database.
- **Skill change:** both skills' *Context*; `frontend-testing` from two lessons:
  1. With the tablet project a run took 8 of the 14 menu days `freeMenuDates` looks at, so the second run on the same database failed with "free menu days in the next 14". **After:** *Context* says free days are a budget of 7 per run, and a test that publishes gives its day back (`deleteMenu` in an `afterEach`) or shares one.
  2. `goToStaffPage` clicked `getByRole('button', { name: 'Menu' })`, which on the tablet also matched *Publish daily menu*. **After:** matched with `exact: true`, and *Context* says why.
  3. CI failed on the Forecast check `getByText(/Not enough order history for a forecast yet|working days, /)`: the page's intro ("the next working days, from past orders") matched too. Locally it passed only because the intro was alone on screen when it checked. **After:** the test waits on the alert or *History read*, which only the API's answer renders, and *Context* says so.
- **Also found by the screenshots:** on Today, a heading per category left one pan alone on a wide row (each pan already names its category), so the pans are one grid in serving-line order; the phone wrapped the countdown inside "4 h 34 min"; Menus cut long dish names off; the forecast's bars were heavier than the chart guidance allows.

### 47 · 2026-11-24 · Finish: the review, `DESIGN.md` (Sprint 5 A5)

- **Asked:** "start A5".
- **Skills:** `impeccable` as guidance without its engine ("Context loading did not run"; `critique.md` against `.impeccable/surfaces/app.md`, `craft-floor.md` before the fixes, `document.md` for `DESIGN.md`, no sidecar: nothing reads it), `angular-frontend`, `frontend-testing`.
- **Result:** the finish review from 110 fresh screenshots (every page, 360, 768 and 1440 px, light and dark), in a session that built none of it; six findings fixed by hand (D26): the staff rail's current page unreadable under the pointer (two `hover:bg-*` classes, the later one in the stylesheet won), "Menu for Today" / "Lunch on Today" / "until 23:59 on today", the order status *Placed* drawn like a button and *Cancel order* wrapping at 360 px, dish names cut off on the phone's ticket (hiding "(SYNTHETIC)"), the phone's sign-in pages never naming CampusCanteen, the window slot's marks breaking onto two uneven rows on a phone. Verdict *ship*. `DESIGN.md` written from the code; README §8.5's design part points to it and the D41 note is gone. 429 specs in 35 files.
- **Skill change:** both skills' *Context*; `angular-frontend` rule 13 gained three lessons from the review (hover never repaints the current or chosen item, a status is not a button lookalike, "today" in a sentence), rule 16 names `DESIGN.md`; `frontend-testing` *Context* says how long the full set of shots takes and how to read them (sticky bars drawn mid-page; the pointer's hover shows, which is how the rail bug was found).

### 48 · 2026-11-24 · The ticket bar, and Reports' date race

- **Asked:** "start to work on the ticket bar" (#82), then "merged, but the CI failed" (the end-to-end log of `main`).
- **Skills:** `angular-frontend`, `frontend-testing`.
- **Result:** #82: on `/ticket` below 1024 px the chosen window, the total and *Place pre-order* are pinned in a bar above the bottom bar (`CartPanelComponent`'s `pinned`). Then `main`'s CI failed in the manager's flow on desktop: Reports showed today's report, not the date the test had typed. The page set its date to the API's today when the settings answer arrived, overwriting a date picked before it; it now keeps a picked date. A spec that fails without the fix; 433 specs.
- **Skill change:** `angular-frontend` rule 8: a default filled in from a late answer never overwrites what the user already typed. **Before:** the rule only said a page loads its data in its constructor, so Reports wrote `this.date.set(settings.today)` unguarded (Menus had the guard). **After:** the rule names the guard and this failure.

### 49 · 2026-11-24 · The live hard-rule Postman demo (Sprint 5 item 7, by M5)

- **Asked:** "alright ive switched back to the main branch. please now do all changes necessary for option B: The Hard-Rule Postman Demo. create the new branch necessary, do all it asks, at the end do the tests as mentioned in step B3, write the commit description and commit and publish"
- **Skill:** `postman-newman`
- **Result:** Added the separate `HardRuleDemo` collection and PowerShell runner. The setup publishes one portion of a uniquely named SYNTHETIC dish on the first free API-picked day 30 to 120 days ahead and registers two students. The runner starts the Race folder in two Newman processes with distinct student sign-ins and cookie jars; a temporary loopback barrier releases both orders only after both clients are ready. It checks overlapping order-request intervals, requires exactly one 201 and one allowed 409, and verifies stock is zero. README §9.3, §12 and §17 were updated; the existing 216-request / 541-assertion suite remains unchanged.
- **What the run taught:** starting both processes together did not always overlap their orders because sign-in latency varied, so the runner now gates them at the loopback barrier. The runner reads setup values and race results from Newman JSON reports because `--export-collection` does not persist runtime collection variables; it invokes Newman through Node directly so the Windows process exit status is available.
- **Checks:** `dotnet build` (0 warnings), `dotnet test` (711 passed), coverage (100% line and branch: 1328/1328 lines, 486/486 branches), the demo twice in a row on one database (both exact 201/409, overlap and zero-stock checks passed), and the unchanged main collection (216 requests, 541 assertions, 0 failures).
- **Skill change:** updated *Context* to distinguish the slice suite from the separate live concurrency demo, document its runner and barrier, and retain the expected result.
- **Integrated (M1, 2026-11-24):** M5's branch started six merges behind `main`; its commit was moved onto `main` without the local plan `docs/plans/sprint-5-parallel-work.md`, and this entry renumbered after 48. Re-checked on top of #85: 0 warnings, 725 tests, Newman 216 requests / 541 assertions twice on a fresh database, then the demo twice on that live API. **Skill change:** README §17 and *Context* now run the demo as `powershell -NoProfile -ExecutionPolicy Bypass -File postman/run-hard-rule-demo.ps1`. **Before:** they gave `.\postman\run-hard-rule-demo.ps1`, which Windows' default execution policy refuses (it stopped the run on M1's machine). **After:** the command works on a default Windows install.

### 50 · 2026-11-24 · The coverage report is no longer committed (D46)

- **Asked:** "integrate M5's branches", and to the open question whether to stop committing `coverage/report/` first: "Yes, D46 first".
- **Skill:** none ran (a one-off change, D26); the `unit-testing` skill was changed by hand.
- **Result:** D46 and ADR-046; `coverage/report/` (102 files) removed from the repository and the whole `coverage/` folder gitignored; README §8.2, §11, §12 (Sprint 2's deliverable notes the change), §13, §15 and §17.
- **Skill change:** `unit-testing`. **Before:** *When to use* and *Done when* said to regenerate the committed report, so every test change rewrote dozens of generated files and made branches conflict (71 of them in M5's `feat/ssa-tuning`). **After:** the report is built and read to check the numbers, never committed; *Done when* checks that nothing under `coverage/` is staged.

### 51 · 2026-11-24 · SSA configuration (Sprint 5 item 3, by M5; their plan's step A1)

- **Asked:** "reanalyze the entire project, understand the current project structure, code, objectives, then analyze the Sprint 5 parallel-work plan and begin option A with step A1."
- **Skill:** `ml-forecasting`.
- **Result:** immutable `SsaOptions` with the existing defaults; configurable SSA window, series length and rank in `AiOptions`, validated at startup with the history minimum tied to the configured window; variant names identify window, series length and rank. The Evaluate tool's no-argument forecaster remains compatible. Added option-validation, custom-rank ML.NET, and configured history-boundary tests; updated the affected integration expectations, appsettings and README §10.4–§10.5. `dotnet test CampusCanteen.slnx --filter "FullyQualifiedName~SsaDemandForecasterTests|FullyQualifiedName~ForecastHandlersOptionsTests|FullyQualifiedName~GetDemandForecastEndpointTests"`: 23 passed across forecasting, API and integration test projects. `dotnet build --no-restore`: 0 warnings, 0 errors. `dotnet format --verify-no-changes --no-restore`: clean.
- **Skill change:** *Context* only, to document the new settings type, API binding and constraints, per-window history minimum, and variant model names. No incorrect skill output; updated because the previous context described only fixed SSA parameters.

### 52 · 2026-11-24 · SSA sweeps and provider decision (Sprint 5 item 3, by M5; their plan's steps A2–A6)

- **Asked:** "ok, add the rest of option A. dont PR, i will manually do it, but do every other step for option A for the sprint"
- **Skills:** `ml-forecasting`, `unit-testing`.
- **Result:** Evaluate accepts one SSA variant or a Cartesian sweep; Seed supports an optional exam-week regime change. Ran 40 variants on each of two SYNTHETIC seeds and recorded all overall and weekday MAEs and exact reproduction commands in README §10.6. No tested variant beat the seasonal-naive baseline on either seed, so `Ai:Provider = Baseline` and the defaults remain unchanged; documented D44 in README §15 and ADR-044. Full verification: `dotnet test --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory coverage/raw` passed 740 tests; ReportGenerator shows 100% (1349/1349 lines, 492/492 branches, 256/256 methods) across the domain, API handlers and forecasting. `dotnet build` succeeded with 0 warnings/errors; `dotnet format --verify-no-changes` was clean; both documented 40-variant Evaluate commands exited 0.
- **Skill change:** `ml-forecasting` Context now lists the Seed regime and Evaluate sweep options, the tool test project, D44 and full SSA variant names. `unit-testing` Context now states the shared TestClock is linked only to test projects that need time; the new tools tests do not use it.

### 53 · 2026-11-24 · Integrating the SSA tuning: ML.NET ignored the rank

- **Asked:** "integrate M5's branches" (after D46, #87).
- **Skills:** `ml-forecasting`, `unit-testing` (D26: the fix and its test by hand).
- **Result:** M5's commit moved onto `main` without its 71 report files (D46); conflicts kept both sides (D44 and D45 in §15 and the skill's *Context*, M5's entries renumbered 51 and 52). Checking the sweep found its 80 rows were only 8 results: every rank and both series lengths gave the same MAE per window. A probe outside the repository showed why. **ML.NET ignores `rank` unless `rankSelectionMethod` is `Fixed`** (the default `Exact` chooses its own), and the series length only buffers observations fed after training, which D36 never feeds. Fix: `Fixed` with a rank, `Exact` (the default, so the automatic rank is unchanged) without; a test that a rank changes the forecast (it fails without the fix); a rank now must be below the window, as ML.NET then requires (`AiOptions` and Evaluate; `w5-r5` threw). Re-ran the sweep with ranks auto, 1–4 on both seeds: the automatic rank matched M5's numbers exactly, the fixed ranks now differ, none beats the baseline, so D44's decision stands (`Ai:Provider = Baseline`). §10.6's 80 rows became one table of seed × window × rank; §10.4, D44, ADR-044, §11, §12 and §18 corrected. 755 tests, 100 % (1433/1433 lines, 504/504 branches), 0 warnings, `dotnet format` clean, Newman 216 / 541 twice.
- **Skill change:** `ml-forecasting` *Context*. **Before:** it said `ForecastBySsa` takes a nullable rank "in `[1, windowSize]`", so the generated code passed `rank` alone and a test only checked the variant's name. **After:** it names the `Fixed` rule and the `[1, windowSize)` bound, says the series length has no effect here, and asks for a test that any new SSA setting changes the forecast, since ML.NET accepts settings it then ignores.

### 54 · 2026-11-25 · Demand a sold-out dish turned away (Sprint 5 item 6, backend)

- **Asked:** "start item 6"; M1 chose, from four questions: API refusals only (a lower bound, the UI already blocks a sold-out dish), once per student, dish and day, the D45 weights only (not the D6 series), two PRs.
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `ml-forecasting`, `unit-testing`, `integration-testing`, `postman-newman` (D26: written directly, following each skill's rules).
- **Result:** R19, D47 and ADR-047. `PlaceOrder` records a `DailyMenu.SoldOut` line through the new `ISoldOutLog` (`EfSoldOutLog`: own scope and save, as `EfForecastLog`, so the refusal never touches the menu's stock or `Version`); table `SoldOutRefusals` keyed by date, dish and student (M1's migration `SoldOutRefusals`); `DemandQueries.TurnedAway` leaves out a student who got the dish later; `GetDailyReport` gains `turnedAway` per dish and day; a D45 weight counts a dish's portions plus those it turned away; Evaluate prints the portions turned away in its weeks. 763 tests (282 integration), 100 % (1449/1449 lines, 508/508 branches), 0 warnings, `dotnet format` clean, Newman 217 / 545 twice on one database.
- **Skill change:** *Context* only, because the code made it untrue (`cqrs`: the port and the R19 row; `efcore-sqlite-repositories`: the table, `EfSoldOutLog`, `TurnedAway`; `ml-forecasting`: `MenuDish.TurnedAway`, Evaluate's line; `postman-newman`: the counts). No wrong output.

### 55 · 2026-11-25 · Turned-away portions on Reports and Today (Sprint 5 item 6, frontend)

- **Asked:** "merged" (#89), the second PR of item 6 as planned.
- **Skills:** `angular-frontend`, `frontend-testing` (D26: written directly).
- **Result:** `DailyReport` and its dishes mirror `turnedAway`; Reports adds a *Turned away* total (six tiles: two columns on a phone, three from 640 px, one row from 1024 px) and column (eight columns at 1024 px, the numeric headers kept on one line, after a shot showed "No-show" breaking at its hyphen); Today names the portions turned away and each dish that turned them away, only when there are any. Shots at 390, 820, 1024 and 1440 px in both themes on SYNTHETIC data arranged through the API (10 portions turned away); the first wording nested "(SYNTHETIC)" inside parentheses and was changed. 446 specs, build clean, end-to-end 24/24 (one phone accounts test failed once in the first run and passed alone and in the full second run).
- **Skill change:** none (*Context* counts only).

### 56 · 2026-11-25 · The day's orders for the counter (Sprint 5 item 9, step C1)

- **Asked:** "start C1" (the step plan's decided defaults, unchanged).
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman` (D26: written directly, following each skill's rules).
- **Result:** UC-19, `GetDayOrders`: `GET /api/v1/orders?date=` for counter staff only (R16); a missing date is `Order.MenuDateRequired` (400), a malformed one `Request.Malformed`. Every order of the date but the cancelled ones, by pickup start, then the student's name, with the dishes' names; no paging. `IDayOrdersReader` (+ `DayOrderRow`, `DayOrderLine`) in the domain, `EfDayOrdersReader` (one `AsNoTracking` projection, names from correlated subqueries, ordered in SQL), `FakeDayOrdersReader`. 4 handler tests, 4 integration tests (two windows and four named students in order, cancelled and other-day orders left out, an empty day, no or a malformed date) and the route in `RouteAuthorizationTests` (5 cases): 776 tests (291 integration), 100 % of lines and branches (1466/1466, 510/510). Postman: `Orders/GetDayOrders` (sign in as counter staff again, happy path on `orderDate`, a day without orders, no date, a malformed date); Newman 222 requests / 560 assertions, 0 failed, twice on one fresh database, and `Orders` alone. README §5 R16, §6 (UC-19), §7 (route 27), §8.2, §11, §12.
- **Skill change:** *Context* only, because the code made it untrue (`cqrs`: the slice and its reader; `efcore-sqlite-repositories`: `EfDayOrdersReader`; `unit-testing`: the fake; `integration-testing`: counts, already stale at 278; `postman-newman`: the folder and counts), and `integration-testing` rule 6 for one wrong output. **Before:** the rule said nothing about the order of rows, so the generated test compared an order's two lines with `Equal`, in the order they were placed; it failed in 5 of 8 runs, because the reader sorts lines by their v7 id and both are created in the same millisecond, where v7 ids are random. **After:** rule 6 says to assert an order only where the slice promises one and to compare one order's lines with `BeEquivalentTo`. The test now does; 8 runs green in a row.

### 57 · 2026-11-25 · The counter page (Sprint 5 item 9, step C2)

- **Asked:** "merged" (#92), then C2 as the step plan says; for the end-to-end test M1 chose "sign-in and states" (below).
- **Skills:** `angular-frontend`, `frontend-testing` (D26: written directly, following each skill's rules).
- **Result:** `/counter` is `CounterPageComponent` (the placeholder page is gone, nothing else used it): today from the API's clock, today's orders (`getDay`) grouped by the menu's windows with `counterWindows` (the window holding the API's time now first and marked *Now*, then those to come, then the ended ones folded in a `details`; an ended window without orders left out), the totals, a name search ignoring case and diacritics, *Mark picked up*, and *Mark no-show* once a window has ended (a hint, the API decides); each refusal shown (`Order.TooEarlyForNoShow` and `Order.NotOnMenuDate` added to `api-error.ts`), the day read again after every action; empty states for no menu, no orders yet, everything handed out. `CanteenClockStore.nowSeconds()`, `OrdersApiService.getDay`, `markPickedUp`, `markNoShow`, the `DayOrder` model, a `chevron` icon. 485 specs in 38 files; e2e 13 tests, 27 runs, green twice on one database. Shots at 390, 820, 1024 and 1440 px in both themes on SYNTHETIC data arranged through the API (a scratch database, cutoff 23:59): they showed seven empty ended windows filling the page and an action named like the status it sets (*Picked up* beside the label *Picked up*), so empty ended windows are left out and the actions became *Mark picked up* and *Mark no-show*. The hand check in the same run (the plan's *Done when*): counter staff find a student by name, mark the order picked up and see it handed out. README §1, §8.2, §8.5, §11, §12; `DESIGN.md` (the folded windows).
- **The plan's e2e flow could not run as written:** the e2e API closes today at 00:00 and the API hands an order out only on its own day, so no order for today exists there. M1 chose, of three options (a second API and dev server for the counter, today open for every e2e test), an e2e test of the counter's sign-in and empty states, with handing out in the specs and the hand check above.
- **Skill change:** `frontend-testing` rule 10, for one wrong output. **Before:** it said to query the DOM by text, so the generated spec compared `textContent`, which runs the words of neighbouring elements together ("Ștefan Ionescu (SYNTHETIC)To collect2 Pasta"); three specs failed, and a *Show*/*Hide* pair toggled with `hidden` failed too, since hidden text stays in `textContent`. **After:** compare a phrase with a `words()` helper and show a state with one element. *Context* of both skills (the counter, `nowSeconds`, the service methods, the fake, the counts, the tablet project, why the counter's e2e test has no order).

### 58 · 2026-11-25 · The end-to-end flake (Sprint 5 item 10, step F1)

- **Asked:** "merged" (#93), then F1 as the step plan says.
- **Skill:** `frontend-testing` (D26: the fix by hand).
- **Result:** Not reproduced as the plan asked (the phone accounts test 20 times, the full suite three times: all green, 20 and 3 × 27). Read instead: the test's second `signOut(page, 'student')` was followed at once by `page.goto('/register')`, while the first waited for `/sign-in`. A temporary test held `POST /auth/sign-out` back one second: as written it failed 6 of 6 (desktop and phone; `/register` sent the still signed-in student to the menu, the screenshot showed it), waiting for the sign-in page passed 6 of 6. A `goto` reloads the app and cancels the request still running, so the cookie stays; a person waits for the sign-in page, so the app is right and the test was wrong. `publisher.e2e.ts` had the same gap (a staff sign-out, then `/register`). Fix: `signOut` in `e2e/support/auth.ts` returns only once a sign-in page shows. Proof: the slow sign-out test with the original steps 6 of 6, the accounts tests on the phone 60 of 60 (20 each), the full suite once on a fresh database and twice on one database, 27 of 27 each time.
- **Skill change:** `frontend-testing` rule 14. **Before:** it said to wait with auto-waiting assertions, which the test did for what it checked, but nothing said a request started by a click must be answered before the page reloads. **After:** wait for what the answer shows before a `page.goto`, and a helper that ends in a request waits for its result itself.

### 59 · 2026-11-25 · Published menus listed and deleted on Menus (Sprint 5 item 11, step E1)

- **Asked:** "#95 merged, start E1" (the step plan's decided defaults).
- **Skills:** `angular-frontend`, `frontend-testing` (D26: written directly, following each skill's rules).
- **Result:** *Published menus* on the Menus page: `PublishedMenusComponent`, a card per menu from the API's today to 14 days ahead (D11) in date order, its dishes in serving-line order with portions ordered of cooked (a deactivated dish under a plain label), its windows with places booked of capacity, *Open* or *Locked* from the API's clock (a hint, R14); *Delete* on an open menu, *Confirm delete* the second time, then `DailyMenusApiService.delete`; the list read again after a publish and after a delete or refusal, the forecast after a delete. `DailyMenu.Locked` and `DailyMenu.InUse` added to `api-error.ts`. 501 specs in 39 files; e2e 14 tests, 29 runs (a menu published on Menus, listed, deleted with the second click, gone; desktop and tablet), green twice on one database. Shots at 390, 820, 1024 and 1440 px in both themes on SYNTHETIC menus arranged through the API (today locked, tomorrow with orders, a later day without): they showed two faults, both fixed and shot again: the refusal `DailyMenu.InUse` appeared in the page's top banner, out of view of the card that was clicked, and at 1024 px the two-column cards were too narrow for the windows, which ran past the card (two columns now from `xl`). README §8.5, §11, §12.
- **Skill change:** `angular-frontend` rule 11, for one wrong output. **Before:** "one banner at a time per page", which the generated page kept at the top, so a delete's refusal far below showed nowhere the manager was looking. **After:** the banner shows where the action was, above the section when the action is far down a long page. *Context* of both skills (the component, the service's methods, the spec counts).

### 60 · 2026-11-25 · A published menu edited on Menus (Sprint 5 item 11, step E2)

- **Asked:** "#96 merged, start E2" (the step plan's decided defaults).
- **Skills:** `angular-frontend`, `frontend-testing` (D26: written directly, following each skill's rules).
- **Result:** `MenuEditorComponent` opens in a published menu's card (*Edit*, one menu at a time, *Cancel* sends nothing): each dish's portions and each window's places with what is ordered or booked as the field's `min`, *Remove* disabled while a dish or window has orders (the count shown under its name), an active dish or a default window (D3) added with the publish form's values; *Save changes*, enabled only when something changed and neither list is empty, sends `PUT` with the full lists (`DailyMenusApiService.update`, `UpdateDailyMenuRequest`). On 200 the status above the list says so and the list is read again; a refusal shows in the card with the editor open (`DailyMenu.BelowReserved`, `EmptySlots`, `DuplicateItem`, `DuplicateSlot`, `UnknownMenuItem` added to `api-error.ts`). 525 specs in 40 files; the e2e flow of E1 now also edits the menu (portions changed and a window removed, saved; the window added back with 6 places, saved): 14 tests, 29 runs, green twice on one database. Shots at 390, 820, 1024, 1440 and 1600 px in both themes, the editor open on a menu with orders and a `DailyMenu.BelowReserved` refusal, SYNTHETIC data: they showed every window's *Remove* wrapped under it at 1440 px (the cards are two columns there, so the editor's two window columns did not fit) and each dish's *Remove* on its own line on a phone; fixed and shot again. README §8.5 (nothing is missing from the UI now), §11, §12 (the deliverable ticked).
- **Skill change:** `angular-frontend` rule 13, for one wrong output. **Before:** breakpoints were described by the screen only, so the editor's windows went to two columns from `sm`, too narrow inside a card of a two-column grid. **After:** a grid inside a card sizes by the card's width. *Context* of both skills (the editor, `update`, the spec counts).

### 61 · 2026-11-25 · The Sprint 5 review and its fixes (Sprint 5 item 8)

- **Asked:** "run the review", then "yes, start the fix PR".
- **Skills:** `code-review` (the Sprint 5 entry in `REVIEW.md`), then `frontend-testing` for the fixes (D26: written directly).
- **Result:** the review of `main` at `6c333f5` (checks from CI run 45631984072: build 0 warnings, format clean, 776/776 tests, 100% lines and branches, Newman 222 requests / 560 assertions twice; 525 specs, 29/29 end to end) found 0 Critical, 0 Major and 2 Minor, both specs missing in the frontend: the counter page's load failures (the settings failing, today's menu failing with an error other than `DailyMenu.NotFound`) and the menu editor's places changed and saved. Three specs added (528 in 40 files); what stays uncovered in the two files is three guards their disabled buttons already prevent and `??` fallbacks for missing names. Both gaps were found only in the frontend's per-file coverage, which is reported and not gated (D33).
- **Skill change:** two gaps the review named. `code-review` and `cqrs` *Context*: **before** "README §5 (R1–R14 …)", stale since R15–R19 were added in Sprint 5, so a reviewer reading only *Context* would not look for the accounts and sold-out rules; **after** "R1 to the latest", with a note to read the list. `frontend-testing` *Done when*: **before** "every request a changed component sends, and every refusal it handles, is asserted in a spec", checked by eye, which missed the two gaps above (the counter's spec tested a failing orders request, which looked like enough); **after** the same rule, checked in each changed file's row of the coverage report.

### 62 · 2026-11-30 · The move to .NET 11 and ML.NET 6 (Sprint 6 item 8)

- **Asked:** "how do we proceed for this migration? make a migration plan after you do some research on this topic", then "I would like to also update the ML.NET version. make all the changes necessary for this".
- **Skills:** none ran: a version move touches configuration, not a slice (D26). The skills whose *Context* named .NET 10 were updated.
- **Result:** researched first (Microsoft's breaking-change lists for .NET 11, ASP.NET Core 11 and EF Core 11, ML.NET 6.0.0's release notes, every package's target frameworks on NuGet), and every check run on .NET 10 before changing anything. Then SDK 11.0.100, `net11.0`, `Microsoft.*` 11.0.0, ML.NET 6.0.0, ReportGenerator 5.6.1 and `dotnet-ef` 11.0.0. The one build failure was NU1510 for two `Microsoft.Extensions.*.Abstractions` references .NET 11 now provides; both removed. Then, asked "can't we make the entire project run on .NET 11, without dependencies back to .NET 10?": transitive pinning, and the dependencies ML.NET and EF Core's design tools still asked for on the .NET 9 and 10 lines pinned to 11.0.0. Build 0 warnings, format clean, 776/776 tests, coverage 100 % (1466/1466 lines, 506/506 branches: C# 15 compiles two `or` patterns into one range check each), Evaluate's sweep and two seeded databases identical, Newman 222/560 twice, 29/29 end to end twice. ADR 050 lists every change, its cause and every breaking change checked.
- **Skill change:** *Context* only. `efcore-sqlite-repositories`: **before** "bump `Microsoft.Extensions.DependencyInjection.Abstractions` to 10.0.12 too", which would now break restore; **after** EF Core 11.0.0 and "never reference a `Microsoft.Extensions.*.Abstractions` package" (NU1510). `ml-forecasting`: ML.NET 6.0.0 on .NET 11, and 6.0.0 still ships no `libiomp5.so` (D40 stays). `cqrs`, `integration-testing`: .NET 11 and `Mvc.Testing` 11.0.0.

### 63 · 2026-11-30 · Students change an order: `UpdateOrder` (Sprint 6 item 1, step OR1, R20)

- **Asked:** "merged" (#100), so the plan's next step, OR1, with its decided defaults.
- **Skills:** `cqrs`, `unit-testing`, `integration-testing`, `postman-newman` (D26: written directly, following each skill's rules).
- **Result:** `PUT /api/v1/orders/{id}` (Student, own order): `Order.CanChange` (the lines, a 400 before anything is read), `CanBeChanged` (R20: `Placed`, before the cutoff) and `Change` (a kept dish keeps its line id, all-or-nothing); `UpdateOrderHandler` checks and moves only what changes (dishes that grow exist and are active, the menu reserves what grows and releases what shrinks, the booking moves), returns an unchanged order without saving, records the extra portions of a sold-out dish (R19) and retries a lost race once (D1). The dish check moved from `PlaceOrderHandler` to `Features/Orders/Shared/OrderedDishes`, as the `cqrs` skill asks of a rule two handlers share. `EfOrderRepository.UpdateAsync` now marks a tracked order `Modified`: with only its lines changed, EF Core wrote the line rows and never compared the order's `Version`, so two changes of one order could both save; an integration test fails without the fix and passes with it. 16 domain, 24 handler and 10 endpoint tests, 5 route x role cases; 831 tests, coverage 100 % (1617/1617, 566/566, 290/290); Newman `Orders/UpdateOrder` (25 requests, every reachable code) on its own menu: 250 requests, 621 assertions, twice on one database, and `Orders` alone on a fresh one. README §5 (R20; R16 and R19 name `UpdateOrder`), §6 (UC-20), §7 (route 28), §8.2, §11 and the rule-to-test table.
- **Skill change:** two missing rules, found while building this step, and *Context*. `efcore-sqlite-repositories`: **before** "`UpdateAsync` confirms the entity is tracked or exists", which let a change to an order's lines alone skip its concurrency token; **after** an aggregate whose children change without its own columns is set `Modified` in its `UpdateAsync`. `unit-testing`: **before** `OnReset` only dropped what a failed attempt added (`orders.Clear`); followed as written for `UpdateOrder`, a retry test would pass on the "nothing changed" path, because the fakes' live order already holds the first attempt's change (seen while writing the tests, so they undo it from the start); **after** `OnReset` puts changed objects back as stored, or the retry test proves nothing. *Context*: `cqrs` (`UpdateOrder`, `OrderedDishes`, its rows in the rules table, two commands retry), `unit-testing` (`OrderBuilder.Placed` with lines, 28 handlers, ReportGenerator 5.6.1 since D50), `integration-testing` (`UpdateOrderAsync`, 306 tests, 129 route x role cases, 28 slices), `postman-newman` (the folder, its variables, 250/621). README §11 said 26 handlers, one fewer than the report already listed; it now says 28.

### 64 · 2026-11-30 · *Change order* in the UI (Sprint 6 item 1, step OR2, R20)

- **Asked:** "merged" (#101), so the plan's next step, OR2, with its decided defaults.
- **Skills:** `angular-frontend`, `frontend-testing` (D26: written directly, following each skill's rules).
- **Result:** *Change order* on a placed order before the cutoff, in My orders and on the order's page, is a link to `/?day=<date>&change=<id>`. The menu page loads the student's orders with the menus, and `CartStore.startChange` fills the ticket with the order's dishes and window. While an order changes, its own portions and its place in its window count as available to it (`ownPortions`, `slotsFor`: hints from the API's numbers; the dish card takes `ownPortions`), the ticket names the order, offers *Discard changes* and saves instead of placing. `CartStore.checkout()` places or saves (`OrdersApiService.updateOrder`, `PUT`), so the menu page and the ticket page send the same way; after a save the order's page says *Order changed.* (`?changed=1`) and now lists the order's dishes. An order no longer placed, or a dish it holds that is no longer offered, is said on the page, never dropped silently. New messages: `Order.NotFound`, `Order.EmptyLines`; `Order.OrdersClosed` now also covers a change. 561 specs in 40 files (33 new; every new line and branch covered, checked in the per-file coverage); the e2e flow `change-order` on desktop and phone, which cancels its order and deletes its menu afterwards so two runs fit the free days: 15 tests, 31 runs, green twice on one database. Shots at 390, 820, 1024 and 1440 px in both themes (SYNTHETIC data): readable at every width but one: in the narrow ticket *Discard changes*, a quiet button, wrapped under the order's name with its text indented by its own padding; it is a secondary button now, whose border lines up with the name, and the shots were taken again at 390 and 1440 px. README §8.5, §11, §12 (item 1's deliverable ticked).
- **Skill change:** *Context* only: `angular-frontend` (`CartStore`'s change mode and `checkout`, `updateOrder`, the menu's `change` input, the order page's `changed`, the dish card's `ownPortions`), `frontend-testing` (561 specs, the `change-order` flow, `openTicket`'s two bar labels, the free-day budget). The store spec built `new CartStore()`, which stopped working once the store injected the orders service; it now uses `TestBed`, as every other spec does.

### 65 · 2026-11-30 · Tables, charts, motion and exports: the foundations (Sprint 6 item 9, step UI1, D51)

- **Asked:** "start UI1" (after "merged", #103).
- **Skills:** `angular-frontend`, `frontend-testing`, and the `dataviz` skill read first as the plan asked (D26: written directly, following each skill's rules).
- **Result:** Apache ECharts 6.1.0 pinned (`npm audit` 0), loaded only by `shared/ui/charts/echarts.ts` as SVG, tree-shaken to the bar, line and custom series and the grid, tooltip, legend and aria components; `cc-chart` (created after the first render, redrawn on a new spec, `ResizeObserver`, disposed with the page, not animated under reduced motion); `ChartThemeStore` (the tokens as colours, read again on a theme switch); the option builders `barChart`, `columnChart` (capacity track, whiskers, one column marked), `stackedBar`, `lineChart` (dashed reference, band), `sparkline`, each with its numbers in a sentence that is the chart's accessible name; `cc-kpi`; the table pattern (`cc-table-frame`, `table[ccTable]`, `button[ccSortHeader]`, `sortRows`); `core/export/csv.ts` and `cc-export-csv`; the motion tokens `reveal` and `count` in `styles.css`, `tailwind.config.js` and `motion.ts`; the chart tokens `chart-1`, `chart-2`, `chart-grid` in both themes, with contrast pairs. No page uses them yet (UI2 on). 667 specs in 49 files (106 new), every new line covered. A temporary gallery page (not committed) at 1440 and 390 px in both themes showed six faults, fixed before the PR: the band's legend took ECharts' default yellow-green; whiskers crossed the values on the columns; the capacity track was near-black in dark; lines from zero flattened the accuracy chart; long dish names squeezed the bars on a phone and its ticks overlapped; header text and sort buttons did not line up. The bundle: the chart chunk is about 575 kB raw, 165 kB transferred, lazy (the plan guessed 150–250 kB; ECharts' core is the bulk, each registered part 3–25 kB); the initial bundle grew by about 3 kB of CSS. README §8.2, §8.5, §11; `DESIGN.md` (*Colors* › *Charts*, *Components*).
- **Skill change:** `angular-frontend` rule 13: "a data table is a table only from the width where its columns fit; below it each row is a card" is replaced by D51's rule (records as tables at every width in the frame, statistics as `cc-chart` specs from the builders with their numbers in text, exports only on staff tables, motion only through the tokens and off under reduced motion), since a skill that still said "cards below" would have rebuilt the cards the teacher asked us to remove. *Context* of both skills: the new components, tokens and helpers; how charts, motion and exports are tested.
- **Lessons:** the `dataviz` validator's categorical checks (lightness band, chroma floor) fail by design on a muted steel palette; the colour-blind and normal-vision separation and the contrast are what apply here, and the two steps pass them (ΔE about 24). `Blob.text()` drops a UTF-8 byte-order mark while decoding, so the first spec of the BOM failed on a right file; read the bytes. ECharts' composed option type is an index signature, so specs read `options['series']`.

### 66 · 2026-11-30 · Chart legends that wrap, and corners chosen one by one (Sprint 6 item 9, after UI1)

- **Asked:** "merged. we need to fix the legend scroll problem. also, another thing we need to watch out for is the rounding corners. not every corner must be rounded up. some can stay straight or just a tiny bit rounded."
- **Skills:** `angular-frontend`, `frontend-testing` (D26: written directly).
- **Result:** the legend left ECharts: a builder returns `legend` items and `cc-chart` draws them in HTML above the plot, so on a phone they wrap like text and push the plot down (UI1 had a legend that scrolled on one line, *1/2*, because ECharts' own legend cannot tell the plot how tall it wrapped). Each key is drawn as its series is (square, line, dashed line, band, whisker); a marked column (the window now) gets its own key. ECharts' legend component is no longer loaded (the chart chunk about 565 kB raw, 160 kB transferred, from 575 and 165). Corners: a bar's and column's free end 2 px instead of 4, square at the baseline; a stacked bar square throughout; the tooltip 4 px; the KPI tile and the table frame 4 px instead of 8. The rule is in `DESIGN.md` *Shapes*: square where an edge meets something, 2 px on a mark's free end, 4 px for what is pressed or read as one thing, 8 px only for panels and the ticket. Shots of the gallery (temporary, not committed) at 1440 and 360 px in both themes. 671 specs (4 new, 8 changed).
- **Skill change:** `angular-frontend` rule 13 now says not every corner is rounded, with the per-corner rule, so later steps (UI2 on) do not round every box by default; *Context* of both skills: the `legend` of a `ChartSpec`, `MARK_RADIUS`, no legend component.

### 67 · 2026-11-30 · Today as a dashboard (Sprint 6 item 9, step UI2, D51)

- **Asked:** "start UI2".
- **Skills:** `angular-frontend`, `frontend-testing` (D26: written directly, following each skill's rules).
- **Result:** `TodayPageComponent` rebuilt on the UI1 pieces: five `cc-kpi` tiles (ordered of cooked, to collect, picked up, no-show, turned away), the status split of every portion cooked as one `stackedBar`, portions per dish as a `stackedBar` (ordered, left; serving-line order; a sold-out dish said so in its label and its row) with a table of the same numbers, the windows as a `columnChart` over their capacity with the window holding `nowSeconds()` highlighted and marked *Now* in its table; a quiet reload every minute (`TODAY_REFRESH_MS`, skipped while one runs, a failed one keeping the numbers shown) and *Updated hh:mm* from the API's `nowLocal`. The pans left Today (a pan is the student's thing to pick, D51). 681 specs (23 for Today, 10 new; what stays uncovered is the fallbacks for a report not loaded yet, which the template never reaches); e2e 31 runs, green twice on one database (the publisher's Today check now waits for *Portions per dish*). Shots at 390, 1024 and 1440 px in both themes on a SYNTHETIC shots database (cutoff 23:59, review only) found two faults, fixed before the PR: on a phone the dish table's first column (name and category on one unbreakable line) pushed every number out of view; and rows headed by `th scope="row"` took the pattern's sticky header style, so they would have stuck to the top of the windows table once its frame scrolled. The Today chunk now carries ECharts (about 580 kB raw, 169 kB transferred, lazy), so the manager's first page loads it. README §8.5.
- **Skill change:** `angular-frontend` *Context*: Today as built; a row's first cell in a `ccTable` is a `td`, since every `.cc-table th` is sticky. `frontend-testing` *Context*: a page with charts provides a do-nothing `CHART_FACTORY` and reads the charts' summaries and tables; a self-refreshing page is tested with fake `setInterval`; Today's shots wait for *Portions per dish*.

### 68 · 2026-11-30 · Reports and Forecast on tables and charts (Sprint 6 item 9, step UI3, D51)

- **Asked:** "start UI3".
- **Skills:** `angular-frontend`, `frontend-testing` (D26: written directly, following each skill's rules; Today's page the model).
- **Result:** `DayReportComponent` (Reports): five `cc-kpi` tiles, each dish as a `stackedBar` (picked up, to collect, no-show, left; by name), the dish table at every width with a sticky dish column and sortable headers (`ccSortHeader`), the windows as a `columnChart` over their places with a table, and *Export CSV* on both tables (the dish file in the table's order). `ForecastPageComponent`: the days as a `columnChart` with the likely range as whiskers replacing the HTML bars, a table of the days, *Per dish* as one table of dishes by day (a dish not on a day's menu marked, a day without a menu named with a link to Menus), *Export CSV* on both (a row per day and dish). `ForecastChartComponent` and `WindowLoadComponent` deleted (nothing else used them). Specs 680 in 47 files; e2e 31 runs green twice on one database (the publisher's Reports check reads the new table); shots at 390, 820 and 1440 px in both themes from a copy of the SYNTHETIC dev database.
- **Skill change:** *Context* of both skills (Reports and Forecast as built, how a page's export is tested, the spec count). The phone shots found the Forecast page 669 px wide at 390 px: the `sr-only` text in cells scrolled out of the frame is absolutely positioned, and with no positioned ancestor inside the frame it widened the document. Fixed once in the pattern (`.cc-table-frame` is `relative` in `styles.css`), not per cell, so UI4's tables cannot meet it; `angular-frontend` *Context* says so.

### 69 · 2026-12-01 · Card lists to tables, with exports (Sprint 6 item 9, step UI4, D51)

- **Asked:** "start UI4".
- **Skills:** `angular-frontend`, `frontend-testing` (D26: written directly, following each skill's rules; Reports' `DayReportComponent` the model).
- **Result:** six pages from cards to tables, each one table at every width that scrolls sideways on a phone with its first column in view: My orders; Week as dishes × days (a column per day with its state and order link, the portions left in each cell); Published menus (a `tbody` per menu, a small bar of the share ordered, the windows counted and listed under *Each window*, the editor in an expanded row that *Edit* opens and closes); Dishes (the edit form in an expanded row); Staff accounts; the Counter (a table per window, its progress as a bar in the header). *Export CSV* on Menus, Dishes, Staff accounts and the Counter (the whole day whatever the search, with the note that it holds students' names); `csvFileName` takes no date for a list that is not a day's. Expanded rows stay as wide as the frame on a phone (`td.cc-expanded`, `.cc-expanded-body`, the frame a size container). Shared spec helpers in `src/testing/dom.ts`. Build clean; 701 specs; e2e 31/31 twice on one database (the Published menus flow now reads the real download); shots at 390, 820, 1024 and 1440 px.
- **Skill change:** both skills' *Context* (the pages as built, `dom.ts`, the spec count), and two lessons. (1) The e2e run found "3left" on Week and "12:15to 12:30" on My orders: Angular drops whitespace-only text between two elements, and the specs passed because `words()` joins pieces with spaces. `angular-frontend` rule 13 now says to write `&ngsp;` there; `frontend-testing` rule 10 says to assert `textContent` too wherever a space between elements matters, and the two specs do. (2) The 1440 px shots showed Week's order links as black boxes beside the state label: a `flex` class cannot override `ccButton`'s `inline-flex`; rule 13 says to give such a button a block of its own. Also from the run, not a skill: a scripted edit opened files without `encoding='utf-8'` and saved two of them in a mix of UTF-8 and cp1252 (`×`, `…`, `–` broke); they were repaired byte for byte before the specs ran. Scripts here always pass the encoding.

### 70 · 2026-12-01 · The forecast log as a CSV download (Sprint 6 item 9, step EX1, D51)

- **Asked:** "start EX1".
- **Skills:** `cqrs`, `unit-testing`, `integration-testing`, `postman-newman` (run in that order), with `efcore-sqlite-repositories` and `ml-forecasting` for their *Context* (D26: written directly, following each skill's rules).
- **Result:** `GetForecastLog`, `GET /api/v1/forecast/logs?from=&to=` (Administrator, R16; on `/api/v1` only, not the brief's alias): canteen-local days in, turned into a UTC range with `CanteenClock.ToUtc`; `IForecastLogReader` in `CampusCanteen.Forecasting` beside `IForecastLog`, `EfForecastLogReader` in `Persistence/Queries/`; the endpoint answers `TypedResults.File` (`text/csv; charset=utf-8`, an attachment named `campuscanteen-forecast-log-<from>-<to>.csv`); `Forecast.InvalidLogRange` (400) for a missing, reversed or longer than 366 days range. `Api/Common/Csv` writes the file by the rules of the frontend's `core/export/csv.ts` (BOM, RFC 4180, CRLF, the formula guard), so both kinds of export open alike. Build 0 warnings; 868 tests (551 unit, 317 integration; the route matrix 134 cases), coverage 100 % (1633/1633 lines, 576/576 branches, 29 handlers); Newman 258 requests / 645 assertions, twice on one fresh database, and the Forecast folder alone.
- **Skill change:** *Context* only, nothing went wrong: `cqrs` (the slice, the `Csv` helper, how a download endpoint returns its file), `ml-forecasting` (rule 15: the log has a route now), `efcore-sqlite-repositories` (the reader), `unit-testing` (`FakeForecastLogReader`, `CsvTests`, 29 handlers), `integration-testing` (317 tests, 134 route cases, 29 slices), `postman-newman` (the Forecast folder, `forecastToday`, the totals).

### 71 · 2026-12-01 · The forecast log downloaded by the administrator; every export checked (Sprint 6 item 9, step EX2, D51)

- **Asked:** "let's start EX2".
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** a *Forecast log* section on `/admin` (`ForecastLogComponent`): *From* and *To* default to the last 30 days up to the API's today, and *Download CSV* fetches route 29 with the sign-in cookie (`ForecastApiService.getLog`, a blob), saves it under the API's `Content-Disposition` name (`attachmentName`) through `SAVE_FILE`, and shows a refusal in the section. The plan said "a link the browser downloads", but a bare link cannot show `Forecast.InvalidLogRange` on the page (the browser would save or open the problem JSON), so the file is fetched and saved like every other export. A blob download's refusal is a blob too: `withProblemFromBlob` reads it back for `problemMessage`. The message stays the API's detail, which names the 366-day limit the API sets (rule 3's exception). Every export checked again: e2e downloads Reports' two, Dishes', Published menus', Staff accounts' and the forecast log, comparing the header and a row with the table (`e2e/support/download.ts`); Forecast's two and the Counter's need history or orders today, which a fresh e2e database cannot have, so a temporary script checked them on a SYNTHETIC copy of the dev database and was deleted. Build clean (initial 328 kB / 89 kB, unchanged); 718 specs in 48 files; e2e 16 tests = 33 runs, green twice on one database.
- **Skill change:** `frontend-testing` *Context*: the first spec run failed, because the refusal's blob is read with a real `Blob.text()` that `whenStable` does not wait for; the skill now says to wait with `vi.waitFor`, to stub a child section that sends its own requests, and names the download helpers. `angular-frontend` *Context*: `getLog`, `DownloadedFile`, `withProblemFromBlob`, `attachmentName` and the admin page's section, and that a file the API builds is fetched as a blob, not offered as a link.

### 72 · 2026-12-01 · The WOW pass: the student's hero band, pans that fill, the ticket that prints, a live pulse (Sprint 6 item 9, step UI5, D51)

- **Asked:** "start UI5".
- **Skills:** `angular-frontend`, then `frontend-testing`; `PRODUCT.md`, `.impeccable/surfaces/app.md` and `DESIGN.md` read as the plan asks (the `impeccable` engine is not installed: guidance only).
- **Result:** `cc-menu-hero` on the student menu (the cutoff ring for today, the day's state, the portions left across the menu counting up with one bar by category); `cc-pan`'s fill grows in and eases to a new level; the order page prints the ticket on `?placed=1` / `?changed=1` (`animate-print`); Today's KPI tiles pulse once when a refresh changes their number (`pulse`, `animate-pulse-once`); `counted()` and `arrived()` in `motion.ts` (the KPI's count moved onto `counted()`); `cutoffShare`, `portionsByCategory`. KPI count-up and charts growing in were already there from UI1. `npm run build` clean, `npm test` 750 in 49 files, `npm run e2e` 33 runs green twice on one database (the ordering flow now checks the hero's portions and the printed ticket); shots of every page at 390, 820, 1024 and 1440 px, both themes, with and without reduced motion, on a SYNTHETIC shots database.
- **Skill change:** `angular-frontend` *Context* (the hero band, the print, the pulse, `counted`/`arrived`) and a lesson: the first `arrived()` turned true on the frame after the component rendered, but the hero band receives its menu later, so the ring and bar were created already full and never grew in; the shots' mid-motion frame showed it, and `arrived(ready)` now waits for the content. `frontend-testing` *Context*: one hand-run scheduler per motion helper, and set `REDUCED_MOTION` before creating the fixture (the first hero spec created it in `beforeEach` and saw no motion). Before/after: improvement 12.

### 73 · 2026-12-01 · Period report API, tests and Postman (Sprint 6 item 4, step RP1)

- **Asked:** implement RP1 (`GetPeriodReport` API, unit/integration tests, Postman, README) on `feat/period-report`.
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman` (read *Context* and followed each skill's rules).
- **Result:** `GetPeriodReport`, `GET /api/v1/reports/period?from=&to=` (Manager, R16; not on `/api` alias): `IPeriodReportReader` and `ReportErrors` (`Report.PeriodRequired`, `Report.InvalidPeriod`, `Report.PeriodTooLong` over 92 days) in `Domain/DailyMenus/`; `EfPeriodReportReader` in `Infrastructure/Persistence/Repositories/` with read-only `AsNoTracking()` grouped SQLite queries over `DailyMenus`, `DemandQueries.CountedLines`, and `DemandQueries.TurnedAway` (no aggregate loaded, no loop over days); `GetPeriodReportHandlerTests` (with `FakePeriodReportReader`), `GetPeriodReportEndpointTests` (asserting equality with `GetDailyReport` sums, empty period, all 400s), `RouteAuthorizationTests` row, and `Reports/GetPeriodReport` Postman folder (5 requests using `GET /canteen/settings` for `today`). Local `dotnet` build/test/Newman deferred to CI or a machine with .NET 11 SDK (`11.0.100` in `global.json`, only `10.0.402` installed locally).
- **Skill change:** *Context* only, nothing went wrong: `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman` updated for `GetPeriodReport`.
- **Merge check (M1 with Claude, 1 Dec):** rebased on `main` after RP1 (#114); entry renumbered 72 → 73 (UI5 had taken 72). Built and verified on .NET 11 for the first time: `dotnet build` and `dotnet format` clean, 889 tests (559 unit, 330 integration; route matrix 139 cases), 100 % lines and branches (1669/1669, 588/588), Newman 264 requests / 661 assertions twice on one database; on the seeded SYNTHETIC history the route answers in about 0.35 s. README §11 and the `integration-testing` and `postman-newman` counts settled; no code change.

### 74 · 2026-12-01 · Forecast accuracy API and shared backtest (Sprint 6 FA1, D52)

- **Asked:** "we will work on FA1, so read all the required information (available in the pdf) for FA1, as well as the code parts necessary, then make a new branch for FA1, and start implementing it according to the pdf."
- **Skills:** `cqrs`, `unit-testing`, `integration-testing`, `ml-forecasting`, `postman-newman`.
- **Result:** Moved Evaluate's rolling-origin logic into `CampusCanteen.Forecasting.Backtest` (its output stayed identical), then added the Manager-only `/api/v1/menu/forecast/accuracy` query: default 10, range 5–20, one-working-day-ahead results against the answering forecaster and seasonal-naive baseline, with MAE/MAPE and daily rows. It is read-only and writes no forecast log. Build: 0 warnings; all 894 tests pass (568 unit/tool, 326 integration); coverage: 100% (1768/1768 lines, 614/614 branches, 318/318 methods; all 30 handlers listed). Newman: 261 requests / 654 assertions, zero failures twice on the same fresh database. Forecast alone: 17 requests / 50 assertions on no history (accuracy 422), then 17 / 58 after four SYNTHETIC weeks (accuracy 200).
- **Skill change:** `cqrs` and `ml-forecasting` *Context* describe the accuracy route and shared backtest; `unit-testing` records the backtest tests and 30 covered handlers; `integration-testing` records 326 tests, 139 route-matrix cases and 30 slices; `postman-newman` records the Forecast folder, its accuracy assertions, and the updated run totals. The first Postman attempt got 401 because I launched the API DLL with the repository root as its content root, so it missed Development's seeded accounts; rerunning with the API project as content root passed, without a code change.
- **Merge check (M1 with Claude, 1 Dec):** rebased on RP1; entry renumbered 72 → 74, and the route and use case moved to **31** and **UC-23** (RP1 had 30 and UC-22, as the parallel-track plan set), in README §6 (table and diagram), §7 and ADR-052's header. `dotnet format --verify-no-changes` failed on the import order in `ForecastEndpoints.cs` and `ForecastHandlers.cs` (CI would have stopped there): fixed with `dotnet format`. Two shared paragraphs FA1 had rewritten keep `main`'s history with FA1's part added (README §11's integration milestones, the `postman-newman` `Forecast` folder). With both: 915 tests (576 unit, 339 integration; route matrix 144), 100 % (1762/1762 lines, 614/614 branches), Newman 267 requests / 670 assertions twice on one database; the Evaluate tool's output is identical to `main`'s on the same database; on the seeded history the route answers in about 0.3 s, `model` `seasonal-naive` (D44), so `forecast` equals `baseline` on every row.

### 75 · 2026-12-01 · A published menu copied to another day (Sprint 6 item 2, step CP1)

- **Asked:** "merged" (after the documents PR), then CP1 as the handoff and the parallel-track plan's §5 describe it.
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only, through the existing `POST /daily-menus`: `MenuCopyComponent` (`cc-menu-copy`) in the expanded row of *Published menus* behind *Copy to…* on every menu, locked ones too (the first free day from the API's today as the default, the same dishes, portions, windows and places, a deactivated dish left out and counted, a day already in the list said under the field, `DailyMenu.AlreadyPublished`, `DateInPast` and `MenuItem.Inactive` shown in the row); *Copy from a past day* on the Menus page loads a past menu (`getByDate`) as a *Past* row that can only be copied or closed, out of the export. `npm run build` clean; 815 specs in 52 files (statements 99 %, branches 93.9 %; the new files 98–100 % of statements, the only lines left are guards behind disabled buttons); a new e2e test on desktop and tablet (publish two dishes, deactivate one, copy to a free day, see both, delete both in the UI; a past day without a menu refused): 18 tests, 36 runs + 1 skipped, green twice on one fresh database; shots of the open copy row with a *Past* row at 390, 820, 1024 and 1440 px, both themes, on a copy of the SYNTHETIC dev database.
- **Skill change:** `angular-frontend` *Context* (the copy form, `source`, `copying`) and two lessons in rule 13: *Copy to…* broke over two lines at 1440 px in the `w-px` actions cell (the shots found it; `whitespace-nowrap`), and the past-day form was named with its field's label, so the e2e `getByLabel` matched both (the form lost its name). `frontend-testing` *Context*: the counts, the copy test's two days, and that "twice on one database" needs a fresh one (the first try reused a database that had already taken a run and reruns, and ran out of free days).

### 76 · 2026-12-01 · Dish descriptions and allergens: domain to API (Sprint 6 item 5, step AL1, D49)

- **Asked:** "start AL1"; then M1 ran the migration (`AddDishDescriptionAndAllergens`) on the branch.
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`.
- **Result:** `MenuItem.Description` (optional, trimmed, at most 300 characters, R21, `MenuItem.DescriptionTooLong`) and `MenuItem.Allergens`, a `[Flags]` enum of the EU's 14 stored as one integer, with `AllergenList` (`Parse` from names in any case, a name twice counted once; `Names` in the list's order; R22, `MenuItem.UnknownAllergen`); `Create` and `Update` take both; every menu-item response carries `description` and `allergens`. `PUT /menu-items/{id}` keeps the dish's own description and allergens when they are omitted, as `isActive` does (`""` and `[]` clear them), so the Dishes page, which sends neither until AL2, cannot wipe them. The Seed tool's four dishes get SYNTHETIC descriptions and allergens. `dotnet build` 0 warnings, `dotnet format` clean; 957 tests (609 unit, 348 integration), 100 % (1808/1808 lines, 630/630 branches, 323/323 methods); Newman 272 requests / 690 assertions twice on one fresh database.
- **Skill change:** *Context* only, nothing went wrong in the generated code: `cqrs` (the R22 row, `AllergenList`), `efcore-sqlite-repositories` (the two columns), `integration-testing` and `postman-newman` (counts, the MenuItems requests). One note for later runs: the migration EF Core 11 generated names its class `_20261201205015_AddDishDescriptionAndAllergens` and uses a file-scoped namespace, unlike the earlier ones (`Accounts`, `SoldOutRefusals`); it builds and applies, and migrations are never hand-edited.

### 77 · 2026-12-01 · Reports over a period on the Reports page (Sprint 6 item 4, step RP2)

- **Asked:** "start RP2".
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only, on route 30 (RP1): `PeriodReport` and its parts in `api.models.ts`, `ReportsApiService.getPeriod`, messages for `Report.PeriodRequired` and `Report.InvalidPeriod` (`Report.PeriodTooLong` keeps the API's detail, which names the limit); Reports gets *Day* and *Period* chips; `PeriodReportComponent` shows the totals as KPI tiles, the no-show rate in words, the days as a line chart of cooked, ordered and picked up with a table, the dishes as a table by name, both tables exported (`campuscanteen-period-days-<from>-<to>.csv`, `campuscanteen-period-dishes-<from>-<to>.csv`). `npm run build` clean; 833 specs in 53 files, the changed files 100 % of statements and branches but two branches of the page (one already uncovered on `main`); the publisher e2e flow reads the same menu as a period on desktop and tablet and downloads both files: 18 tests, 36 runs + 1 skipped, green twice on one fresh database; shots at 390, 820, 1024 and 1440 px, both themes, on a copy of the SYNTHETIC dev database. `app.routes.spec.ts`'s `/manage` case timed out (5 s) in the full local run on this branch and on `main` alike, and passes alone: not this change.
- **Skill change:** `angular-frontend` *Context* (the period view, `getPeriod`) and a note on `csvFileName`: with `to` equal to `from` it keeps one date, so the plan's `report-*` name would have given a one-day period's dish file the day report's name with other columns; the period's files are `period-*`. `frontend-testing` *Context*: the counts, `periodReport()`, and that a KPI's `trend` is a `cc-chart` too, so a spec finds a section's chart inside its section (the first run read the sparkline instead of the line chart).

### 78 · 2026-12-02 · The forecast's accuracy on the Forecast page (Sprint 6 item 3, step FA2)

- **Asked:** "start FA2".
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only, on route 31 (FA1, D52): `ForecastAccuracy` in `api.models.ts`, `ForecastApiService.getAccuracy` (the API's 10 days), `problemDetail` in `api-error.ts` (`Forecast.InvalidAccuracyDays` keeps the API's detail, which names its limit); the Forecast page loads the accuracy in its own request and shows *How accurate it has been*: `ForecastAccuracyComponent` with KPI tiles to one decimal, the errors in a sentence, the forecaster, a line chart of ordered and forecast, a table with each day's signed difference and *Export CSV* (`campuscanteen-forecast-accuracy-<from>-<to>.csv`). While the baseline answers (D44) the baseline's line, columns and tiles are left out and the sentence says the forecast is the baseline. `Forecast.NotEnoughHistory` is an empty state in the API's words (the app-wide message speaks of the forecast's 5 days; the accuracy needs other days, which the API counts); `MODE_LABELS` moved to `forecast-labels.ts` with `forecasterLabel(model)`. `npm run build` clean; 856 specs in 54 files, the changed files at 100 % of statements and branches but the page's three `?? ''` branches already open on `main`; the publisher e2e flow accepts either answer of the accuracy (the empty state on a fresh database): 18 tests, 36 runs + 1 skipped, green twice on one fresh database; shots at 390, 820, 1024 and 1440 px, both themes, on a copy of the SYNTHETIC dev database (10 days checked, off by 25.6 portions a day, 6.3 %). The full local `npm test` again timed out `app.routes.spec.ts`'s `/manage` case at 5 s (as on `main`; passes alone).
- **Skill change:** `angular-frontend` *Context* (the accuracy section, `getAccuracy`, `problemDetail`, `forecast-labels.ts`) and two things the shots found, not the specs: "6.3 %" broke between the number and the sign at 1440 px (a no-break space now), and the first frame's `maxHeight="24rem"` cut the tenth row of the default 10 days (dropped). `frontend-testing` *Context*: the counts and `forecastAccuracy()`.

### 79 · 2026-12-02 · The counter's page refreshes itself (Sprint 6 item 6, step CR1)

- **Asked:** "start CR1".
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only: `CounterPageComponent` reads the day again every `COUNTER_REFRESH_MS` (30 s, `setInterval`, cleared on destroy) while the tab is not hidden, no action or read runs and the search box has no focus; the 30 s read is quiet (the button keeps *Refresh*, an action's message stays), a failed read's message goes with the next read that succeeds, and each read takes a number so an answer overtaken by a later read (a quiet read still out when *Mark picked up* reads the day) changes nothing. *Updated 12:41, refreshes every 30 seconds* beside *Refresh*, from the answer's `nowLocal` (the plan said `nowSeconds()`; right after a read they are the same, and Today already takes `nowLocal`). The empty state's "Refresh to see new orders" now says new orders show by themselves. `npm run build` clean; 867 specs in 54 files (11 new), the page at 100 % of statements and lines, its branches but `main`'s five `??` fallbacks; no e2e change (the counter's flow still presses *Refresh*), its test green on the desktop, tablet and phone.
- **Skill change:** `angular-frontend` *Context* (the counter's refresh and its guards) and `frontend-testing` *Context* (the counts; a hidden tab through `vi.spyOn(document, 'visibilityState', 'get')`, an overtaken read through `http.match`). No wrong output.

### 80 · 2026-12-02 · Dish descriptions and allergens in the UI (Sprint 6 item 5, step AL2, D49)

- **Asked:** "start AL2".
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only, on AL1's wire format: `Product` gains `description` and `allergens` (`ALLERGENS`, the EU's 14 in the API's order), `CreateMenuItemRequest`, `UpdateMenuItemRequest`'s optional pair (*Deactivate* still sends neither, so it keeps them); `MenuItem.UnknownAllergen` gets a message, `MenuItem.DescriptionTooLong` keeps the API's detail (it names the limit) and shows under *Description*. Dishes: a *Description* field and `cc-allergen-picker` (the 14 as toggle chips, chosen ones in the list's order) in the add form and the row editor; the table shows the description's first line under the name and an *Allergens* column; the export adds both. Students: each pan shows the description (one line and *More* / *Less* past `DESCRIPTION_PREVIEW`, 40 characters) and "Allergens: …" or *No allergens listed*; the D49 note once above the serving line. `DESIGN.md` *Allergens*. `npm run build` clean; 890 specs in 56 files (23 new), the new files at 100 %; the publisher flow adds a dish with a description and two chips and the student sees them, the ordering flow (desktop and phone) checks a pan's allergens, *No allergens listed* and the note once: 18 tests, 36 runs + 1 skipped, green twice on one fresh database. Shots at 390, 820 and 1440 px, both themes, on a SYNTHETIC seeded database. The full local `npm test` again timed out `app.routes.spec.ts`'s `/manage` case at 5 s (passes alone).
- **Skill change:** two wrong outputs. (1) The description under the dish's name had `max-w-[36ch]`: it widened the sticky first column on a phone until it covered the row's *Edit* (the shots' script could not click it; no spec or e2e flow edits a dish with a description on a phone). Now `w-0 min-w-full truncate`, and `angular-frontend` rule 13 says a second line in a sticky first cell takes the column's width, never sets it. (2) The ordering e2e flow expected "Celery, Milk" as sent; the API returns the list's order ("Milk, Celery"). `frontend-testing` *Context* says so at `createDish`. Both skills' *Context*: the models, the picker, the pan, the note, the counts.

### 81 · 2026-12-02 · Student sign-up with a verified university email: the API (Sprint 6 item 11, step EV1, R23, R24, D53)

- **Asked:** "go with the recommendations. this item goes in this sprint", then, after the decision (#124), "merged".
- **Skills:** `cqrs`, then `efcore-sqlite-repositories` (M1 created the migration `AddPendingRegistrations`), `unit-testing`, `integration-testing`, `postman-newman`.
- **Result:** R23 (`Account.CheckStudentDomain`, `Accounts:StudentEmailDomains`) and R24 (`PendingRegistration`, `VerificationPolicy`, `IPendingRegistrationRepository`, `IVerificationCodeGenerator`); two new error types, `TooManyRequests` (429) and `Unavailable` (503); `IEmailSender` in the domain with two adapters in `Api/Common/Email/` (`SmtpEmailSender` on .NET's `SmtpClient`, `PickupFolderMailbox`), chosen by `Email:Mode` when first asked for, so a test host's settings still choose; slices `SendRegistrationCode` (route 32, 202; the email sent before anything is saved) and `VerifyRegistration` (route 33, 201; a wrong code counted and saved), and the Development-only route 34 (`GET /api/v1/dev/mail/latest-code`) that Newman and the end-to-end tests read the code from; route 20 untouched until EV2. No `Retry-After` on the 429 (the message names the seconds; the 202 gave `resendAt`): ADR 053 corrected. Build clean, `dotnet format` clean; 1044 tests (676 unit, 368 integration; route matrix 146 cases), 100 % (2041/2041 lines, 704/704 branches, 359 methods, 33 handlers); Newman 295 requests / 751 assertions twice on one fresh database, `Accounts` alone green. The end-to-end tests were not re-run: no frontend change and route 20 unchanged.
- **Skill change:** one wrong output. The slice was first named `RequestRegistrationCode`, following `cqrs`'s naming (a name from the use case). `tests/coverage.runsettings` excludes `*Request*` (the request records), so the handler fell out of the coverage report while the summary still said 100 %; only checking the report's handler list showed it. Renamed to `SendRegistrationCode`; `cqrs` *Slice layout and naming* now says a slice name never contains `Request`, `Response` or `Endpoint` nor ends in `Command`, `Query` or `Handlers`, and `unit-testing` already says to count the handlers in the report (now 33). Every skill's *Context*: the new routes, types, fakes, the factory's mail folder, the Postman folders and counts.

### 82 · 2026-12-02 · Student sign-up with a verified university email: the register page, route 20 retired (Sprint 6 item 11, step EV2, D53)

- **Asked:** "merged" (after EV1, #125), the item's second step as the plan sets it.
- **Skills:** `angular-frontend`, `frontend-testing`; `integration-testing` and `postman-newman` to move their students off route 20; `cqrs` for the removal.
- **Result:** the register page in two steps: the details send `POST /accounts/register/code` and *Check your email* takes the 6-digit code (`POST /accounts/register/verify`), then signs in with the kept password; *Send a new code* and *Change details*; messages for `Account.RegistrationNotFound`, `CodeWrong`, `CodeExpired`, `CodeAttemptsExceeded`, `Email.SendFailed`, while `EmailDomainNotAllowed` and `CodeResendTooSoon` keep the API's detail (the domains and the wait are the API's). No countdown to the next code: the 202 has no time now and the browser's clock is not the canteen's (D31), so the page shows the API's 429 (ADR 053). Route 20 (`RegisterStudent`) removed with its handler and tests; the integration tests sign students up through the factory's `RegisterStudentAsync(client, email, …)` on `@info.uaic.ro`; Postman's ten student set-ups sign up in three calls (code, the Development mailbox, verify), `Auth`'s Setup verifies, `RegisterStudent`'s four cases `SendRegistrationCode` lacked moved there; the hard-rule demo signs its two students up the same way (not run here: M1 runs its `.ps1`). End-to-end: `register` does both steps, `sendDetails`, `enterCode`, `latestCode`; the accounts test also meets an email outside the university and a wrong code. Checks: build and `dotnet format` clean; 1031 tests (671 unit, 360 integration; route matrix 145 cases), 100 % (2023/2023 lines, 696/696 branches, 357 methods, 32 handlers); Newman 313 requests / 737 assertions twice on one fresh database, `Accounts`, `Auth`, `DailyMenus`, `Orders`, `Reports`, `Authorization` each alone green; 906 specs in 56 files; end to end 36 runs + 1 skipped, twice on one fresh database.
- **Skill change:** `angular-frontend` and `frontend-testing` *Context* (the page, the service, the e2e helpers); the integration, Postman, unit-testing and cqrs *Context* counts and helpers. No wrong output from a skill. Two things only the shots found, fixed on the page: *Send a new code* refused as too soon showed under *Code*, which looked like the typed code was wrong (now the banner), and the address in *We sent a 6-digit code to …* broke mid-domain at 1440 px (now on a line of its own). A spec found one more: `type="email"` drops the spaces a test typed, so the field reads back trimmed.

### 83 · 2026-12-02 · Chart forms chosen by the viewer: the foundations (Sprint 6 item 12, step CH1, D54)

- **Asked:** "start CH1".
- **Skills:** `angular-frontend`, then `frontend-testing`; the `dataviz` skill's validator for the palette.
- **Result:** frontend only, no page changed yet. `echarts.ts` registers the pie series and the universal transition: the chart chunk went from 567.98 kB raw / 165.44 kB transferred to 607.34 / 177.74 kB (+12.3 kB transferred, under ADR 054's 20 kB, so the morph stays). New option builders `pieChart` (pie and donut, the total in the hole), `groupedBars`, `percentBars`, `fillColumns`, `divergingColumns`, with `percents`, `fitsPie`, `PIE_MAX`, `signed`; `withMotion` turns each series' universal transition on or off. Eight categorical tokens `chart-cat-1` to `8` in both themes (adjacent pairs, the eighth beside the first included: colour-blind ΔE 9.4 light / 12.6 dark, normal vision 19.8 / 16.8, every slot 3:1 on `surface`; the validator's lightness and chroma checks fail on the steel slot by design), read as `ChartTheme.categorical`, their 16 contrast pairs in `styles.contrast.spec.ts`. `ChartChoiceStore` (`cc.chart.<chartId>`) and `cc-chart-choice` (*Show as*, a radio group) with twelve `form-*` icons. A temporary `dev/charts` gallery (deleted) shot every form at 360 and 1440 px in both themes, plus frames mid-morph. `npm run build` clean; 996 specs in 58 files (90 new), the new files at 100 % (store, control, theme) and `chart-options.ts` at 100 % of statements in the full run; `npm audit` 0. No e2e change (no flow uses it yet).
- **Two decisions of ADR 054 changed, from what the shots and the validator showed** (the ADR now says so, for M1 to confirm in review): (1) a share's slices keep the page's order instead of "largest first": even the `dataviz` reference palette fails colour-blind checks on all pairs and passes only on neighbours, so sorting by size would put any two hues side by side, and a dish's colour would follow its rank; (2) each slice is labelled outside with its share only, and the legend names each part with its value and share: at 360 px the plan's "name, value and percent" outside was cut to "…".
- **Skill change:** `angular-frontend` and `frontend-testing` *Context* (the builders, the store, the control, the palette, the counts, how to test the fit and the control). No wrong output from a skill. One bug only a browser showed: every form switch that changed the chart's height (bar 5 rem → donut 18 rem, stacked → side by side) jumped instead of morphing, because the `ResizeObserver`'s `resize()` came after the new options and redrew them without animation. `cc-chart` now applies the new height and resizes before `setOption`, and resizes only on a real size change. Measured by counting the distinct SVG frames after a click (3 before, 13 to 41 after); the first count read the control's icon `svg`, not the chart's, and said nothing animated at all.

### 84 · 2026-12-02 · Chart forms chosen by the viewer on Today and Reports (Sprint 6 item 12, step CH2, D54)

- **Asked:** "merged" (after CH1, #129), the item's next step as the plan sets it.
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only. Six charts on *Show as*, each with its `chartId`, its forms in a `computed` and its spec built from `ChartChoiceStore`'s form: Today's split (*Bar*, *Donut* with the portions cooked in its hole, *Pie*), Today's dishes (*Stacked*, *Side by side*, *Share* of the portions ordered in serving-line order, a sold-out dish said), Today's windows and the day report's (*Columns*, *Line*, *Fill*; one `windowChart` in `features/manage/window-chart.ts`; Today's window now marked in every form, in *Line* on its axis label), the day report's dishes (*Stacked*, *Side by side*, *100 %*, *Share* of the portions cooked) and the period's days (*Lines*, *Columns* up to `PERIOD_COLUMNS_MAX_DAYS`, 14). *Share* is offered with 2 to 8 dishes (`fitsPie`); a remembered form no longer offered shows the default. The tables, the words, the exports and Today's refresh are the same in every form. `npm run build` clean; 1016 specs in 58 files (20 new), the three components and `window-chart.ts` at 100 % but Today's older `?? []` fallbacks; no e2e change (CH3 adds the flow). Shots of each chart in each form at 360 and 1440 px, both themes, from a SYNTHETIC seeded database with today's menu and 28 orders placed through the API (cutoff 23:59 for review only), plus frames mid-switch.
- **Skill change:** `angular-frontend` *Context* (where the control sits, how a page offers and reads its forms, `window-chart.ts`) and `frontend-testing` *Context* (the counts; a page's form is chosen in a spec by clicking its radio). No wrong output from a skill, and nothing only the shots found: *Show as* drops under the heading in the narrow windows column by itself (`flex-wrap`), and a switch to *Share* grows the ring in rather than morphing, which fits, since the share counts something else.

### 85 · 2026-12-02 · Chart forms chosen by the viewer on Forecast, the pie's labels after its slices, the end-to-end check (Sprint 6 item 12, step CH3, D54)

- **Asked:** "merged" (after CH2, #130), with the fade of a pie's labels added to CH3 (M1, after CH2's mid-switch shots showed the shares and the donut's total beside a ring that had not grown yet).
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only. Forecast's days offer *Columns* (whiskers) or *Line* (the range as a band, now said in the line's words as the whiskers are: `lineChart` adds "(likely 350 to 460)" where the band is a range); the accuracy offers *Lines*, *Columns* side by side or *Difference* (forecast less ordered, above and below zero), with no baseline while the baseline answers, as before; its control sits in the page's section heading once the accuracy has loaded, the component reads its own form (`ACCURACY_FORMS`). A pie's shares, leader lines and total now come in after its slices: `pieChart` returns an `enter` spec without them, `cc-chart` draws it, merges the settled options on ECharts' `finished` (`ChartHandle.on` / `off`) and marks the plot `data-labels-in`, which fades the new text in over 200 ms (`styles.css`, off under reduced motion); a pie followed by a pie (Today's refresh every minute, donut to pie) is drawn whole. The publisher e2e adds a second dish through the API so the day report offers *Share*: the donut's words give the table's 3 cooked of each, and the form outlives a reload. `npm run build` clean; 1033 specs in 58 files (17 new); e2e 18 tests, 36 runs and 1 skipped, green twice on one fresh database; `npm audit` 0. Shots of Forecast in each form at 360 and 1440 px, both themes, from CH2's SYNTHETIC shots database.
- **Skill change:** `angular-frontend` *Context* (`enter`, the `finished` merge and `data-labels-in`, Forecast's forms) and `frontend-testing` *Context* (the counts; a child's form set through the store; `FakeChart.finish()`; a fade is measured per frame in a browser). **What only the browser found, three tries:** a merge after a set 200 ms made the labels jump from 0 to 1 halfway through the ring (the switch from bars enters a new series, which runs longer than the update time); after 400 ms they still came before the ring had closed (`finished` came at about 1 s); and ECharts fades in a label it creates on a first draw, but not one added or made visible by a merged draw, hence the CSS fade. Element screenshots were too slow to time any of it: the per-frame sampling of the label's computed opacity and the ring's extent in the page settled it. The plan's e2e on Today's split could not run: e2e never has a menu for today (the 00:00 cutoff), so the check is on Reports, where the flow has a menu.

### 86 · 2026-12-02 · The sign-up code sent to a real inbox: Gmail's API, MailKit for SMTP, the live-mail profile (Sprint 6 item 13, step EM1, D55, D56)

- **Asked:** "start EM1"; after the live check failed, "go with option 1, merge it into item 13" (D56, #132), then "update #132 and build the adapter now".
- **Skills:** `cqrs` (the email adapters in `Api/Common/Email`), `unit-testing`, `integration-testing`, `angular-frontend` and `frontend-testing` (the hint).
- **Result, first half (D55):** `SmtpEmailSender` on **MailKit 5.0.0** (MIT, with MimeKit.Core; its `System.Formats.Asn1` 10.0.0 is pruned by the SDK): `Email:Smtp:Security` replaces `EnableSsl`, `TimeoutSeconds` bounds the whole send, only `IsMailServerFailure` and the deadline become `Email.SendFailed`, logged with the step (connect, sign-in, send), the kind and the server's reply; a failed QUIT after sending is ignored. `MimeMessageFactory` (text, plus HTML as `multipart/alternative`; `Auto-Submitted`, `Message-ID` on the sender's domain, `Date` from `TimeProvider`); `EmailMessage.HtmlBody`, which the handler writes. `EmailOptions.Problems()` names each missing setting at startup; one startup log line says where email goes. `UserSecretsId`, the `http-live-mail` profile, the register page's spam hint. Tested against **`TestSmtpServer`** (`SmtpServer` 11.1.0, MIT, in the test process).
- **The live check failed, and why:** Gmail closed the connection at AUTH. Two of the first tries were M1's secrets stored with the README's `<…>` placeholders kept (the startup check caught the sender; the password's shape was read masked); then, with the right values, still a hang-up. Ruled out one by one, with no credential seen by Claude: Python's `smtplib` hung up too (not MailKit), a made-up account too (not the account), on 587 and 465, on the home network and a phone's hotspot (not the network), with Google's own certificate (no interception). Recorded in ADR-056.
- **Result, second half (D56):** `GmailApiEmailSender` (`Email:Mode` `GmailApi`, now `http-live-mail`'s): the refresh token of `Email:Gmail` for an access token, kept until a minute before it expires (one refresh at a time); the same MIME message base64url in `raw`; two plain `HttpClient` calls (named client `gmail-api`), no Google package; a refused token, an error status, a network failure or the timeout is `Email.SendFailed`, logged with Google's error; a 401 drops the kept token. Google's two addresses are settings, so **`TestGmailApi`** answers for them on a free localhost port (Kestrel in the test process). M1 set up the Google side (the consent screen stays in Testing with the team account as test user: publishing needs a homepage and a privacy policy; the token lasts 7 days, README §17 says how to renew it). The MailKit adapter stays as `Mode` `Smtp`. Checks: build and `dotnet format` clean, clock grep clean; 1071 tests (702 unit, 369 integration), 100 % (2034/2034 lines, 696/696 branches, 357 methods, 32 handlers). **Live check (M1):** the code reached a real `@info.uaic.ro` inbox (not spam) through Gmail's API, and the student signed in with it; M1 judged the wrong-token check unneeded (its path is the integration tests' `invalid_grant`). Newman and the end-to-end tests were green twice on one fresh database before the Gmail adapter (313 requests / 737 assertions; 36 runs + 1 skipped) and were left to CI after it, the pickup folder being unchanged.
- **Skill change:** *Context* only: `cqrs` (the email files), `unit-testing` (`Common/Email`, outside the coverage scope, which is the domain, Forecasting and `Api.Features`; the plan's "100 % with no new exclusion" held trivially, the adapters' tests are what prove them), `integration-testing` (`TestSmtpServer`, `TestGmailApi`, 369 tests). No wrong output from a skill. Two lessons for docs, both now in README §17: a placeholder written as `<…>` gets typed with its brackets, so examples use bare words; and `Email:From` without `<…>` around the address is refused, so the example is the bare address.

### 87 · 2026-12-02 · The Sprint 6 review and its fixes (Sprint 6 item 7, RV)

- **Asked:** "start the review", then "go ahead with the fix PR".
- **Skills:** `code-review` (sprint-end mode on `main` at `fae48f7`, everything since `6c333f5`, #100–#133: Sprint 6's entry in `REVIEW.md`), then `cqrs`, `unit-testing`, `integration-testing`, `angular-frontend` and `frontend-testing` for the fixes.
- **Result:** three findings, each fixed with a test that fails without the fix. **1 (Critical):** `UpdateOrder` checked the cutoff with one `clock.UtcNow`, then, after the menu and dish reads, called `order.Change` with a second one and threw its result away. If the cutoff passed in between, the menu's moved portions and booking were saved and the order was not. The handler now reads the clock once per attempt and passes that instant to `CanBeChanged` and `Change`. The `_ =` stays: with one instant `Change` cannot fail, and a checked branch would be unreachable under the 100 % branch gate. Test: the dish read moves the fake clock 31 minutes (`FakeMenuItemRepository.WhileReadingByIds`); without the fix the order kept 3 portions while the menu gave them back. **2 (Major):** `GmailApiEmailSender` threw `JsonException` (500) on a 200 token answer that is not JSON. It is now `Email.SendFailed` (503); `TestGmailApi.AnsweringTheTokenWithAPage` proves it (500 without the fix). **3 (Minor):** when the code verified but the sign-in after it failed, the register page said the account could not be created. It now opens `/sign-in?reason=created`, which says *Your account was created. Sign in with your email and password.* Two specs; README §8.5. Checks: build 0 warnings, `dotnet format` clean, clock grep clean; 1073 tests (703 unit, 370 integration), 100 % (2035/2035 lines, 696/696 branches, 357 methods, 32 handlers); `npm test` 1035/1035 in 58 files, `npm run build` clean. Newman and the end-to-end tests are left to CI: no route, request or e2e flow changed.
- **Skill change:** `cqrs` rule 5 (improvement 14) and `angular-frontend` rule 11 (improvement 15), both with a before and after below; `cqrs` *Context* (the Gmail adapter's non-JSON token answer); the test counts in `frontend-testing` and `integration-testing` *Context*.

<!--
Template for the next entries:

### N · YYYY-MM-DD · <short title>

- **Asked:** "<the request, as typed>"
- **Skill:** `<name>`
- **Result:** <what was generated; build/test/Newman outcome>
- **Skill change:** <none | what changed in SKILL.md and why> (before/after below when the output was wrong)
-->

### 88 · 2026-12-05 · The UI in three languages: the groundwork, the shells, the sign-in pages and the error messages (Sprint 7 item 1, step L1, D57)

- **Asked:** "yes" (to starting item 1's first step, after its step plan).
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only. `@angular/localize` 22.2.5 (the polyfill, the types; npm moved `@angular/build`'s own Babel 8.0.x copies up to one shared 8.1.5, which `@angular/localize`'s `@babel/core` needs; nothing else changed in the lock, `npm audit` 0). `main.ts` picks the language (stored, else the browser's if ours, else English), fetches `/locale/messages.<language>.json`, loads it, registers `ro`, `en-GB` and `fr`, sets `<html lang>`, and only then imports the app and starts it with `LOCALE_ID`: a `$localize` in a module-level `const` (the error messages, the navigation, the route titles) is read when its module loads, so a static import of the app would have read them in English. `LanguageStore`, `plural()`, `cc-language-switch` on the sign-in and register pages, in Me and at the staff rail's foot; `CartStore` in `sessionStorage`. Marked and translated (164 texts): the shells, navigation, account card, theme switch, reveal button, sign-in and register pages, Me, every error code's message, the cutoff lines, the page titles; Romanian and French written by Claude (the French to be read by a reader of French before `v1.0.0`, D57). `npm run i18n:check` (extract, then every id and its placeholders in both files) runs in CI after the build; it was seen failing (exit 1) on an id removed and a placeholder dropped on purpose, and passing again once they were back. `npm run build` clean · 1082/1082 specs (47 new) · end to end 36 runs passed, 1 skipped (Edge) · a temporary shots script in Romanian and French at 360 and 1440 px, which also proved the cart kept over a switch to French and a first visit from a Romanian browser.
- **Skill change:** `angular-frontend`: *Context* (the start-up order, the language store, the switch, the cart's storage, what is translated so far) and a new rule 17 (every text marked with a fixed id and translated in the same change; whole sentences, never pieces; plurals; what is not marked; the languages' conventions; shots in Romanian and French). `frontend-testing`: *Context* (the counts, `setup.ts`, languages in specs and e2e, the ticket link's accessible name). No wrong output from a skill; two things only the browser showed: the French *Mes commandes* in Me wrapped beside its long hint at 360 px (the hint was shortened), and the ticket link's accessible name reads *Ticket , 1 plat*, with a space before the comma, as it already did in English.

### 89 · 2026-12-05 · The UI in three languages: the student's area, one RON format and flags on the switch (Sprint 7 item 1, step L2, D57)

- **Asked:** "start L2."
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only. Marked and translated (147 texts): the menu page, its hero band, the dish card, the pan, the pickup window, the ticket and its page, This week, the order page, My orders, the 14 allergens' names (`ALLERGEN_NAMES`, the API's values kept as keys) and *No allergens listed*; counts through `plural()` (Romanian *1 loc*, *3 locuri*, *20 de locuri*). One RON format, the `ron` pipe (`12,50 RON` in Romanian and French, `12.50 RON` in English) instead of the currency pipe. `dayLabel` in `canteen-time.ts` for "Today, …" (one id with the shell's). `cc-cart-panel` takes the menu day as `date` and words its own lunch line: it used to cut "Today, " off the label it was given, which no translation would survive. The order statuses as `Record<OrderStatus, string>` (also covers *Placed* and *Cancelled*, which the page showed as the API's raw value). The switch's flags as SVG files in `src/flags/` (Romania, the United Kingdom, France; `alt=""`, `aria-hidden`), M1's ask of 5 Dec; ADR 057 and §15's D57 row amended. A dish's category stays as the manager typed it. `npm run build` clean · `npm run i18n:check` 311 of 311 in both · 1097/1097 specs (15 new) · end to end 36 runs passed, 1 skipped (Edge) · shots in Romanian and French at 360 px, Romanian at 1440 px, the switch in both themes.
- **Skill change:** `angular-frontend`: *Context* (`dayLabel`, the `ron` pipe, `ALLERGEN_NAMES`, the flags, what is translated so far), rule 13 (the flags, the one colour that is not a token) and rule 17 (a text in a tight place is translated as short as the English; a number and its unit never part at a line end). `frontend-testing`: *Context* (the counts, `loadTranslations` in a spec, the no-break space in a price, how a shots script finds links and the add button). No wrong output from a skill; the shots found three things the specs could not: the French *Passer la précommande* pushed *jusqu'à 12:15* under it in the ticket's pinned bar (now *Précommander*, and the Romanian *Precomandă*), the countdown broke between *4* and *min* (now a no-break space before each unit), and My orders read *d'abord.Une* (a `&#32;` alone between `@if` and its text is whitespace Angular drops; `&ngsp;` keeps it).

### 90 · 2026-12-05 · The UI in three languages: the counter, the administrator, shared UI and charts (Sprint 7 item 1, step L3, D57)

- **Asked:** "start L3".
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only. Marked and translated (111 texts): the counter (statuses, counts, windows, actions, messages; an order with no student name gets its own sentence instead of *The order: picked up.*), its export's headers and values (with the page, not left for L5), the administrator's page (every sentence that names a role written once per role, `ROLE_TEXTS`, since *Make* + a lower-cased label could not be translated), the staff export, `cc-forecast-log`, *Export CSV*, the chart-choice control's forms and *Show as*, `cc-kpi`'s *of* and trend, and the chart builders' own words and summary joints (`WORDS`, `outOf`, `likelyText`). The language and theme switches became wrapping rows. `npm run build` clean · `npm run i18n:check` 422 of 422 in both · 1100/1100 specs (3 new: the counter's unnamed pick-up and no-show, a switch to manager) · end to end 36 runs passed, 1 skipped (Edge) · shots of the counter (SYNTHETIC orders for today, a window now, one to come, two ended) and the administrator's page in Romanian and French at 360 and 1440 px.
- **Skill change:** `angular-frontend`: *Context* (what L3 translated, the shared ids, the switches' layout) and rule 17 (no full stop after a formatted date in a translation; named button groups wrap). `frontend-testing`: *Context* (the count). No wrong output from a skill; the shots found three things: the staff rail's language switch (L2's flags) overlapped *Română* and cut *Français*, since a third of the rail is narrower than a flag and the name; the theme switch cut the Romanian *Dispozitiv* and *Întunecat* the same way (L1); and the counter's intro read *sam. 5 déc.. Remettez*, because the French and Romanian short dates end with a full stop.

### 91 · 2026-12-05 · The UI in three languages: the manager's dishes and menus (Sprint 7 item 1, step L4, D57)

- **Asked:** "start L4".
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only. Marked and translated (174 texts): Today, Dishes and the allergen picker (its chips now by `ALLERGEN_NAMES`), Menus, Published menus, the menu editor, the copy form, the day report and the pickup windows' chart, with the exports of those pages (headers and values, like L3's counter, rather than in L5); the words they share in `MANAGE_WORDS`; `windowText` moved from the counter to `canteen-time.ts` (`@@window.range`); the dishes' prices through the `ron` pipe; Published menus' row label through `dayLabel`. Plurals: two whole-message ICUs (a menu's window count, Today's portions turned away) and `plural()` for the publish message and the pickup summary; the copy form's summary was reworded (*Dishes with their portions: 5. Pickup windows with their places: 12.*), since two plurals in one sentence cannot keep one id. `npm run build` clean · `npm run i18n:check` 596 of 596 in both · 1101/1101 specs (1 new: `windowText`) · end to end 36 runs passed, 1 skipped (Edge) · shots of Today, Menus (editor and copy form open), Dishes (editor open) and the day report in Romanian and French at 360 and 1440 px, on a scratch database with SYNTHETIC menus and orders for today.
- **Skill change:** `angular-frontend`: rule 17 (an attribute with an interpolation is never marked; a plural is a whole message) and *Context* (what L4 translated, `MANAGE_WORDS`, `LABELS`, `windowText`, the shared ids, *Show as* by its row's width). `frontend-testing`: *Context* (the count; `words()` and a styled number before a full stop). Wrong output: the skill's rule 17 named `i18n-aria-label` for attributes without saying that one holding `{{ }}` becomes a property binding, so 18 accessible names built that way built cleanly and threw NG0303 on a `ul` in 115 specs (improvement 16). The shots found *Show as* running out of Today's narrow pickup windows card in French at 1440 px (its names hid by the viewport's width, not the card's: now a container query on its heading row) and, in Romanian at 360 px, the report's four forms past the card's edge (*Show as* now wraps above the buttons). Not translated, as settled: a dish's category; the category hint keeps *Soup, Main, Side, Dessert* in English, since those names choose the food colour.

### 92 · 2026-12-05 · The UI in three languages: forecast, reports and the categories (Sprint 7 item 1, step L5, D57)

- **Asked:** "start L5".
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only. Marked and translated (84 texts): Forecast (the page, `MODE_LABELS`, `cc-forecast-accuracy` with its sentence as two whole messages and three verdicts), the period report and the Reports page, with the forecast's, accuracy's and period's export headers; `MANAGE_WORDS` grew the forecast's columns, with `rangeText` and `dateSpan`. The forecast's note is the UI's own sentence (the API's `note` is a constant). `categoryLabel` in `food.ts` shows exactly *Soup*, *Main*, *Side*, *Dessert* in the language wherever a category shows (M1's answer after L4); data, search, exports and the colour keep the typed word. `Forecast.NotEnoughHistory` and `Report.PeriodTooLong` became messages of the UI's own with the numbers read from the API's `detail` (`numbered`, `historyShortfall`; the detail when they cannot be read), so the forecast's message no longer says *at least 5* itself. `cc-kpi`, the accuracy's sentence and the period's no-show rate write numbers in the locale (*6,3*). The sweep for unmarked text (a script over every inline template's text and text attributes, and a grep of string literals in code) found nothing left: its hits were inside marked parents, the product's name and data values. `npm run build` clean · `npm run i18n:check` 680 of 680 in both · 1110/1110 specs (9 new: the numbered messages, `historyShortfall`, `categoryLabel`, a Romanian KPI).
- **Skill change:** `angular-frontend`: rule 3 (a limit the API sets, said in the language, through `numbered`), rule 17 (every number through the locale) and *Context* (what L5 translated, `categoryLabel`, the numbered messages, `MANAGE_WORDS`' additions). `frontend-testing`: *Context* (the count). Wrong output: the skill had no rule that a number follows the locale, so `cc-kpi` printed the accuracy's *6.3* in Romanian and French, and rule 3's exception left two codes in the API's English with no way to say them in the language (improvement 17).

### 93 · 2026-12-05 · The cart in the database: the API (Sprint 7 item 7, step C1, D60, R28)

- **Asked:** "start C1".
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`.
- **Result:** the `Cart` aggregate (`CartLine`, `CartErrors`, `ICartRepository`), the `Carts` table with its lines as one JSON column (EF Core's complex collection on the `_lines` field; migration `AddCarts`, M1's), routes 35 `GetCart` and 36 `SaveCart` for students, `PlaceOrder` removing the day's cart in its save. An empty cart deletes the day's cart with no menu or clock check; two first saves at once are retried once on the unique index, so the last save wins. 1182 tests (43 unit, 41 integration more), 100 % (2224/2224 lines, 768/768 branches, 34 handlers); the `Carts` Postman folder (26 requests), Newman 347 requests and 801 assertions twice on one database. README §5 (R28, R16), §6.2 (UC-25, UC-26), §7, §8.2, §9.2, §11.
- **Skill change:** `cqrs`: rule 7 (a list element in a request body is a `readonly record struct`) and *Context* (the `Carts` resource, the `Cart` aggregate, the two slices' rows). `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`: *Context* (the table and its JSON mapping, `EfCartRepository`, `FakeCartRepository`, the helpers and counts, the folder and its variables). Wrong output: `SaveCartLineRequest` was a class, so a `null` line was a 500; the integration test for it caught it (skill improvement 18). `PlaceOrderLineRequest` and `UpdateOrderLineRequest` are classes too: the same 500, left for its own fix.

### 94 · 2026-12-06 · The cart in the database: the UI (Sprint 7 item 7, step C2, D60, R28)

- **Asked:** "start C2".
- **Skills:** `angular-frontend`, then `frontend-testing`.
- **Result:** frontend only. `CartsApiService` (routes 35, 36) and its models; `CartStore` reads a day's saved cart in `forDate(date, dishes, slots)` (a dish no longer on the menu left out, the saved window kept in the day's windows) and saves the whole cart 500 ms after the student's last change, one `PUT` at a time, never while a placed order is changed (that stays in `sessionStorage`, with the cart's day); a failed read or save is said on the ticket (`syncError`) and the cart kept; sign-out sends a waiting save, then forgets the cart in the browser only; the ticket page reads the cart itself when opened after a reload. Messages for `Cart.MenuDateRequired`, `MenuItemRequired`, `InvalidQuantity`, `DuplicateLine` and the two cart sentences in three languages (686 texts). The new e2e `saved-cart` (fill, sign out, sign in: same dishes, total and window; desktop and phone); the languages test now gives its menu day back. `npm run build` clean · `npm run i18n:check` 686 of 686 · 1155/1156 specs (45 new; the one failure is `app.routes.spec.ts`' `/manage` timing out under a full run, which fails the same way on `main` and passes alone) · end to end 40 runs passed, 1 skipped, twice on one fresh database (Edge). README §8.2, §8.5, §11, §12 (item 7's deliverable ticked).
- **Skill change:** `angular-frontend`: rule 10 (a delayed save goes before a reload or a sign-out) and *Context* (`carts`, the new `CartStore`, `saveNow`, `reset`, the switch). `frontend-testing`: *Context* (counts, `src/testing/cart.ts`, fake timers restored first, the free days). Wrong output, all found by the e2e runs, not the specs: the language switch reloaded while the cart's save was still waiting (a dish added just before was lost), then, once that save was sent first, while an earlier save was on its way (lost once in four runs): `saveNow` now waits until no save is on its way (improvement 19). Also found: since L6 each run held 8 free menu days and the second run on one database failed, so the languages test gives its day back.

### 95 · 2026-12-06 · The share of a dish (Sprint 7 item 8, step Q1, D61, R29)

- **Asked:** "start Q1".
- **Skills:** `cqrs`, `unit-testing`, `integration-testing`, `postman-newman`, then `angular-frontend` and `frontend-testing`.
- **Result:** R29: `Canteen:MaxShareOfDishPercent` (20, 1 to 100), `DailyMenuEntry.MaxPerOrder(share)` = `max(1, floor(share × PortionsTotal))`, `DailyMenu.CheckShare(lines, share)` and `Order.TooManyPortions` (422), checked by `PlaceOrder`, `UpdateOrder` (the full new list) and `SaveCart`; every menu answer gives each dish `maxPerOrder`. First M1's fix from C1: `PlaceOrderLineRequest` and `UpdateOrderLineRequest` are `readonly record struct`, so a `null` line is 400 `Request.Malformed`. No migration. The cart's *+* stops at `min(maxPerOrder, portionsLeft + own)` (`CartStore.limitOf`), the pan says *At most 2 per order* and the ticket *One order takes at most 2 of this dish.* in three languages (689 texts). 1216 tests (27 unit, 7 integration more), 100 % (2254/2254 lines, 780/780 branches, 34 handlers); Newman 353 requests and 818 assertions twice on one fresh database, and `DailyMenus`, `Orders`, `Reports`, `Carts` each alone; 1164 specs; end to end 40 runs passed, 1 skipped (Edge). README §5 (R29), §6.2, §7, §8.5, §11, §12 (item 8's deliverable ticked), §15 (D61), §17; ADR 061.
- **Plan change:** D61 put `maxPerOrder` on route 9 only, but the student's menu and ticket read the range (route 8): it is on every menu answer (the shared `MenuEntryResponse`), noted in D61 and ADR 061.
- **Skill change:** `cqrs`, `unit-testing`, `angular-frontend`, `frontend-testing`: *Context* (the option, the domain methods, the rule's row, `TestCanteenOptions`, `limitOf` / `atShare`, the fakes' share of 2, counts). Wrong output: the integration tests that reach *sold out* set the share to 100 % and still asked 11 of 10 portions, which R29 refuses first at any share; they now let another order take portions before asking for no more than the total (improvement 20). `postman-newman` said to dump the collection with LF line ends, which would have rewritten every line of a file kept with CRLF; the check that the file round-trips caught it (improvement 21).

### 96 · 2026-12-06 · Passwords: the security stamp, changing one's own and the administrator's reset (Sprint 7 item 2, step PW1, D58, R26)

- **Asked:** "go with the recommendations" (item 2's step plan and M1's answers of 6 Dec).
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`.
- **Result:** `Account.SecurityStamp` (128 random bits, new at every password change), `Account.CheckPassword` (R15's length, split from `CanCreate`), `SetPassword`, `ResetStaffPassword` (staff only), `Account.CurrentPasswordWrong` (422). The cookie carries the stamp (`AccountClaims`), and `SessionCheck` ends a session whose stamp differs or is missing. `SignIn` returns `SignedInAccount` (the response and the stamp, which never goes into a body). Route 39 `ChangePassword` (`PUT /me/password`, every role; the endpoint gives this session a new cookie) and route 40 `ResetStaffPassword` (`PUT /accounts/staff/{id}/password`, Administrator); 37 and 38, the reset by email, come in PW2. `PendingPasswordReset` (R25's aggregate, no slice yet) and `EmailedCode`, the code rules `PendingRegistration` now shares. M1's migration `AddPasswordChange` (`Accounts.SecurityStamp`, `PendingPasswordResets`). 1280 tests (42 unit, 22 integration more), 100 % (2361/2361 lines, 806/806 branches, 36 handlers); the route matrix 165 cases; Newman 368 requests and 852 assertions twice on one fresh database, and `Accounts` alone. README §5 (R26, R18), §6.2 (UC-27, UC-18), §7, §8.2, §9.2, §11, §12 (the review is M1's).
- **Plan change:** existing accounts keep an empty stamp (no hand-written `UPDATE` in the migration): their cookies have no stamp and end once, and after a new sign-in the empty stamp matches until the first password change.
- **Skill change:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`: *Context* (the stamp, the two slices, `SignedInAccount`, the table and column, `StaffPassword` / `MyPassword`, counts) and two rows in `cqrs`' rules table. No wrong output. One lesson written into `postman-newman`'s *Context*: requests that change a password act on the staff account the run made, never a seeded one, since the seed never resets a password and a changed seeded one breaks every later run and the development database.

### 97 · 2026-12-06 · Passwords: a student's forgotten password reset by an emailed code (Sprint 7 item 2, step PW2, D58, R25)

- **Asked:** "start PW2" (item 2's step plan and M1's answers of 6 Dec).
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`.
- **Result:** route 37 `SendPasswordResetCode` (`POST /accounts/password/reset/code`, open: 202 with no body for every email of the right shape; only a student gets a code, by R24's rules, emailed by `PasswordResetCodeEmail` in ro/en/fr with the subject ending in the code, before the reset is saved; a refused send or a lost save is still 202) and route 38 `ResetPassword` (`POST /accounts/password/reset`, open, 204: the email's shape and R15 first; an unknown email, a non-student and no reset all `Account.CodeWrong`; a wrong code counted and saved; a right one sets the password, a new stamp, and removes the reset in one save; no sign-in). `Account.CheckEmail` split from `CanCreate`; `IPendingPasswordResetRepository` + EF + fake (a missing reset is `CodeWrong`); `Shared/CodeEmail` (the sign-up email now written by it too, the same output) and `Shared/TypedCode` (the typed code's check, now also `VerifyRegistration`'s). No migration. 881 unit and 466 integration tests, 100 % (2498/2498 lines, 850/850 branches, 38 handlers); Newman 398 requests, 914 assertions, twice on one fresh database, and `Accounts` alone.
- **Plan change:** the plan said "only an active student"; a student is never deactivated (R18 reaches staff only), so the `IsActive` check could never be false for a student and its branch could never be covered: dropped from both handlers, with a comment.
- **Skill change:** `cqrs` rule 1 step 5: the save's failure is returned, except on a route whose rule says the answer never changes (R25's route 37). *Context* of `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman` (the two slices, the shared helpers, the repository and its fake, the routes, counts) and two rows in `cqrs`' rules table. No wrong output.

### 98 · 2026-12-06 · Passwords: the UI (Sprint 7 item 2, step PW3, D58, R25, R26)

- **Asked:** "start PW3" (item 2's step plan and M1's answers of 6 Dec).
- **Skills:** `angular-frontend`, `frontend-testing`.
- **Result:** `/forgot-password` (two steps, routes 37 and 38, the request in the page's language, `?reason=reset` on the student sign-in page, which links to it); `cc-change-password` (route 39) as a section of Me and in a dialog from the staff rail's account card; *Reset password* on each Staff row in a dialog (route 40); `cc-dialog`, the first dialog (the browser's modal `<dialog>`), and `shared/ui/passwords.ts` (the confirm check's message, moved out of the register page). Every form that sets a password carries a hidden, read-only username field with the account's email, never sent. `Account.CurrentPasswordWrong` has its message; on the forgot page `Account.CodeWrong` also names the email, since the API answers it for an email with no student account. 30 texts in ro and fr (719 each). 1214 specs in 65 files (50 new); a new e2e file `passwords` (3 flows on desktop and phone), 23 tests and 46 runs green twice on one fresh database; shots in ro and fr at 360 px and the rail at 1440 px, light and dark.
- **Shots found:** the sent-to sentence put the email on a line of its own (*Si* alone above it, register's `block` copied); it is inline now. A third button in a Staff row pushed *Deactivate* out of view at 1440 px; *Reset password* went last so the existing actions stay where they were (the Romanian row was already cut before PW3).
- **Skill change:** *Context* of `angular-frontend` (the four service methods, the forgot page, the change form and the card's `changePassword`, the staff page's dialog, `cc-dialog`, `passwords.ts`, the hidden username field) and `frontend-testing` (counts, the `passwords` flow, dialogs in jsdom: no `showModal`, so the attribute is read). No wrong output.
- **Not yet:** the live check (a reset code in a real `@info.uaic.ro` inbox through `http-live-mail`) waits for M1's new Gmail refresh token; item 2's deliverable stays unticked until then.

### 99 · 2026-12-08 · A limit on wrong sign-ins (Sprint 7 item 10, step S1, D62, R30)

- **Asked:** "build S1" (the plan `sprint-7-added-items.md` and ADR 062), after M1 chose on 8 Dec that a student's password reset lifts the lock (ADR 062 had said the lock simply ends).
- **Skills:** `cqrs`, `unit-testing`, `integration-testing`, `postman-newman`, `angular-frontend`, `frontend-testing`.
- **Result:** `SignInThrottle` (`ISignInThrottle`, a singleton in memory on `TimeProvider`: a sliding window per email and per client address, a blank email for the address only, a sweep once a window); `SignIn` checks it first (the right password refused while locked, nothing counted), counts each refusal and clears the email's count on success; `ResetPassword` clears it once saved. `AccountErrors.TooManySignIns(wait)` (429) carries the wait in the new `Error.RetryAfter`, which `ErrorHttpMapping.ToProblem(error, response)` writes as `Retry-After`. Three canteen settings, checked at startup; Development counts 500 per address, since Newman (about 14 wrong sign-ins a run) and the end-to-end tests fail sign-ins on purpose from `localhost`. The UI words the code with the API's minutes (`numbered`), and the students' page adds a link to a new password. 4 texts in ro and fr (739 each). 917 unit and 483 integration tests, 100 % (2558/2558 lines, 870/870 branches, 39 handlers); Newman 409 requests, 932 assertions, twice on one fresh database, and `Auth` alone; 1253 specs in 69 files; e2e 25 tests, 50 runs, all green in Edge; shots in ro, fr and en at 360 px and 1440 px.
- **Check first (from the plan):** before S1, Newman made about 9 wrong sign-ins a run and the e2e 2 per browser project, with one seeded account among them: the administrator without its code, each time followed by its successful sign-in, which clears the count. Nothing fails a seeded account 5 times.
- **Shots found:** the French link to a new password wrapped and kept the `ml-1` of the inline *Go to* link, starting off the text's edge; it is now a line of its own at a tap's height.
- **Skill change:** *Context* of all six (the throttle, `Error.RetryAfter`, `ToProblem(error, response)`, the settings, the slice rules, counts, the lock request, the page's link); `integration-testing` names the shared address count of a factory; `frontend-testing` says how an end-to-end test fails sign-ins; `angular-frontend` rule 17: add translations as text (improvement 22).

### 100 · 2026-12-08 · An email confirming a placed order (Sprint 7 item 11, step E1, D63)

- **Asked:** "start E1" (the plan `sprint-7-added-items.md` and ADR 063).
- **Skills:** `cqrs`, `unit-testing`; integration test, Postman and specs by their skills' rules.
- **Result:** `PlaceOrder` emails the student after a successful save (the retry's too), never on a refusal; a failed send is still 201 (the sender logs it). `OrderConfirmationEmail` writes the day, the window, each dish with its amount, the total in RON and the cutoff, as text and HTML, in `ro`, `en` or `fr` (day and month names written out, so no machine's culture data changes the text; no six-digit word in the subject, which `PickupFolderMailbox` would read as a code). `EmailText` in `Common/Email`: `Pick` (now also behind `CodeEmail.Pick`) and `Html`, which encodes only `& < > " '`. Route 12 takes an optional `language`; `CartStore.toOrder()` sends `activeLanguage()`. 940 unit and 484 integration tests, 100 % (2676/2676 lines, 868/868 branches: `CodeEmail.Pick`'s switch moved to `Common/Email`, outside the scope, with its own tests); Newman 409 requests, 932 assertions, twice on one fresh database (the happy-path order asks for `ro`; its email read in `.mail/`); 1253 specs in 69 files; `npm run build` clean. Live check with real email: M1's, with a new Gmail token.
- **Skill change:** `cqrs` *Context* (`EmailText`, `PlaceOrder`'s email), rule 1.5 (an email that only reports what was saved goes after the save and its failure is not returned) and the slice table's D63 row; `unit-testing` and `integration-testing` *Context* (the `EmailText` tests, the count). No wrong output to fix.

### 101 · 2026-12-08 · A QR code on the ticket, scanned at the counter (Sprint 7 item 12, step QR1, D64)

- **Asked:** "start QR1" (the plan `sprint-7-added-items.md` and ADR 064): check `qrcode` and `jsqr` licences and sizes first.
- **Skills:** `angular-frontend`, `frontend-testing`.
- **Check first:** `qrcode` 1.5.4 MIT, `jsqr` 1.4.0 Apache-2.0 (as ADR 064 says), both pinned, `@types/qrcode` 1.5.6 for the types; `npm audit` 0. Built, `qrcode`'s browser entry is about 8 KB and `jsQR` about 27 KB compressed, each a lazy chunk; the first page is unchanged.
- **Result:** frontend only, no API change. `shared/ui/qr.ts` (`orderQrText`, `orderIdFromQr`, `qrPath`, and the tokens `QR_MATRIX`, `QR_DECODER`, `CAMERA`, each importing its package when first called) and `cc-qr-code` (one SVG path in the new `qr-ink` / `qr-paper` tokens, dark on white in both themes); the order page shows the code while the order waits to be picked up; the counter's *Scan ticket* opens `cc-qr-scanner` in a `cc-dialog`, and a code read shows its order (search cleared, ended window opened, row outlined, its first button focused), or says it is not ours or not today's (after reading the day once more). 15 texts in ro and fr (754 each). 1300 specs in 72 files (47 new); e2e 26 tests, 53 runs and 1 skipped, twice on one fresh database in Edge (the new `qr-ticket` test reads the student's real code through a stand-in camera); shots of the ticket in en, ro, fr and dark at 360 px, the counter at 360 and 1440 px, and a scan of today's order on a 23:59-cutoff database.
- **Bad output, found by the e2e run, not the specs:** (1) `qrcode` drew nothing in the browser: its CommonJS exports reach the app's bundle as `default`, while in Vitest the named `create` exists, so every spec passed. (2) The camera started when the counter page opened: content projected into `cc-dialog` is created with the page even while the dialog is closed, so the scanner read the code at once and the dialog then opened on a dead scanner; the specs' camera never resolved, so none saw it. Fixed with `module.default ?? module` and `@if (scanning())` around the scanner, with a spec that counts camera requests. (3) The shots: an outline on the found `tr` hid under the sticky first cell and the row's tint under its cells' ground; the row is now marked on its cells (`.cc-table tr[data-found] > td`, inset shadows), and its status label, whose `sunken` ground the row now had, takes `surface` there (M1 asked for it after the shots).
- **Skill change:** `angular-frontend` rule 14 (a package one page needs is a dynamic import in a token's factory; CommonJS in `allowedCommonJsDependencies`, `module.default ?? module`; improvement 23) and *Context* (`cc-dialog` creates its content with the parent, the QR helpers and component, the counter's scan); `frontend-testing` *Context* (settling a promise no zone tracks, the scanner's specs, the stand-in camera in e2e, the counts, `qr-ticket` on the tablet; improvement 24).

### 102 · 2026-12-09 · The accessibility pass (Sprint 7 item 5, WCAG 2.2 AA)

- **Asked:** "Analyze the repo and the codebase and plan the work for item 5 so we can complete it today. After you finish with item 5 I want you to create a PR." (M4)
- **Skills:** `angular-frontend`, `frontend-testing`; the checklist of what to look at by hand read from the vendor skill `ux-designer` (`references/03-accessibility.md`, not edited).
- **Check first:** `@axe-core/playwright` 4.14.1 (MPL-2.0, a development dependency, pinned; `npm audit` 0). No CI change: the scans run inside `npm run e2e`.
- **Result:** frontend only, no route or rule changed, no new decision (it carries out D43's quality floor). **The automated check:** `expectNoA11yViolations` (`e2e/support/a11y.ts`: the WCAG 2.0 to 2.2 A and AA tags plus `label-content-name-mismatch`, nothing disabled or excluded), `accessibility.e2e.ts` (all 18 routes in en, ro, fr and the dark theme on the desktop project, in English on the phone) and 36 scans of opened states in the existing flows. **By hand** (throwaway Playwright instruments and the browser pane, then deleted): keyboard walks of every area at 360 and 1280 px, reflow at 320 px in the three languages with and without WCAG's text spacing, 640 × 400 (200 %), target sizes, reduced motion, forced colours, hover and focus content, names and roles; M4 then listened with a screen reader, from a list of 20 steps, before the PR opened: nothing heard wrong. **Fixed:** the skip link (it left every page but the menu), the focus after a navigation and after a control is replaced (`shared/ui/focus.ts`: `focusContent`, `followNavigation`, `focusWhenRendered`, `revealFocused` and `ccFocusRoom`; `cc-skip-link`), what is said (the cart's `said`, the counter's counts, a field's error, My orders' banners), six accessible names, the staff drawer (`inert`, the focus back to *Menu*, Escape inside a dialog), the focus ring cut in four places, four small targets, the rail's tips and the charts' tooltip (1.4.13), forced colours, and three smaller ones (*Add to cart* described by its dish, the menu editor's heading level, *Scan ticket*'s `aria-haspopup`). 2 new texts in ro and fr (756 each). 1360 specs in 74 files (60 new); e2e 33 tests, 67 runs and 2 skipped, twice on one fresh database. The record is `DESIGN.md` (*Accessibility*): what was checked, how, by whom, the conventions, the findings and the known limits.
- **Bad output, and where it came from:** the skills said nothing of accessibility beyond the focus ring, 44 px and `aria-current`, so seven sprints of pages built from them had the faults above, and no test looked: axe, added first, found only the names; the rest needed a keyboard and a list of what to look at. During the run: (1) the *Change password* scan ran before the dialog's fields were in the page and failed on an empty dialog: a scan now follows an assertion that the state shows. (2) My first fix for the cut ring on the menu's days was padding and `scroll-padding`; measured in the browser, the last day still stood 1 px from the scroller's edge (Chrome scrolls a focused control just into view and ignores `scroll-padding` there), so the fix became `ccFocusRoom`. (3) The instruments' first keyboard walk measured inside `requestAnimationFrame` and reported every stop as hidden; measured in the `focusin` handler it was right. (4) I wrote in `DESIGN.md` that *Add to cart* already named its dish; the code did not, so the button got `aria-describedby` and the sentence went.
- **A second run found what the first could not:** the first full end-to-end run was green; the second on the same database failed two flows with `target-size` on the menu's days. Not a page fault: with more dishes on the menu the last click had scrolled the page, the sticky bar lay over half of the chips' row, and axe measured what was left (12.5 px). The helper now scrolls to the top before it scans; both runs were then repeated on a fresh database.
- **Skill change:** `angular-frontend` rule 18 (accessibility: no bare `href="#…"`, one `h1`, the focus after a swap, what is said, names, inert, hover content, 44 px, room for the ring, forced colours, the scans; improvements 25 to 27), *Context* (the focus helpers, the skip link, `CartStore.said`, the drawer, the table frame) and a *Done when* line (walk it once with the keyboard); `frontend-testing` rule 16 (a new page goes into `accessibility.e2e.ts`, a new state gets a scan after an assertion that it shows, fix the page and never the scan), *Context* (the helper, the flow, the focus in specs, the counts) and a *Done when* line.

### 103 · 2026-12-09 · Dish ratings: the API (Sprint 7 item 13, step RT1, D65, R31)

- **Asked:** "start RT1" (M1), from the local step plan: the domain `DishRating`, route 42, route 16 lines' `liked`, route 30 dishes' ratings; the model change described for M1's migration.
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`.
- **Result:** `Domain/Ratings` (`DishRating`, its own aggregate beside `Order`: `IsOpen`, `CanRate`, `Rate`; `NewDishRating`, `DishRatingErrors`, `IDishRatingRepository`); route 42 `RateOrderDishes` (`PUT /orders/{id}/ratings`, Student, 204, a lost race on the (order, dish) index retried once); route 16 gives each line `liked` and each order `canRate`; route 30 each dish `thumbsUp`, `ratings` and `likedShare` (`null` with none). M1's migration `AddDishRatings`. Three details ADR 065 left open, settled and recorded there (*As built*): `canRate`, `likedShare`, a missing `liked` refused. 1495 tests (979 unit, 516 integration; route matrix 177 cases), 100 %: 2786/2786 lines, 908/908 branches, 40 handlers; Newman twice on one fresh database, 419 requests, 963 assertions, and `Orders` and `Reports` alone.
- **Bad output, and where it came from:** (1) route 16's reader looked up a line's rating by `order.Id` inside the lines' projection: EF Core needs SQL `APPLY` for that, SQLite has none, and every `GET /me/orders` was a 500, even for a student with no orders. The build and the unit tests (a fake reader) could not see it; the integration tests did, once the migration was in. The subquery now correlates on the line's own `OrderId`, and `efcore-sqlite-repositories` says so (improvement 28). (2) The period reader's extra lookups pushed `LoadDishesAsync` to complexity 11 (CA1502): the ratings moved to their own method returning a tuple, whose default needs no `??`. (3) My own script put the period report's new Postman check in the request's pre-request script instead of its test script; caught in the diff before any run, so no skill change.
- **Skill change:** `efcore-sqlite-repositories` (*Read interfaces*: a nested projection's subquery refers only to its own row; *Context*: `DishRatings`, `EfDishRatingRepository`, the two readers), and every skill's *Context* for the new slice, fake, helpers, load test, folder and counts.

### 104 · 2026-12-09 · Dish ratings: the UI (Sprint 7 item 13, step RT2, D65, R31)

- **Asked:** "start RT2" (M1): the rating buttons on a picked-up order's page, the report's *Liked* column and its CSV.
- **Skills:** `angular-frontend`, `frontend-testing`.
- **Result:** the models (`StudentOrder.canRate`, each line's `liked`, `DishRatingRequest`, `PeriodReportDish`'s `thumbsUp`, `ratings`, `likedShare`), `OrdersApiService.rateDishes` (route 42), three `DishRating.*` messages in `api-error.ts`, the icons `thumb-up` and `thumb-down`; the order page's *How was it?* (a thumbs up and down per dish, `aria-pressed`, each press saved at once and said in a live region, the API's refusal as an alert); the period report's *Liked* column (*67 % of 3 ratings*, a dash heard as *Not rated*) and the CSV's *Thumbs up* and *Ratings*. 19 texts in ro and fr (775 each). 1373 specs in 74 files (13 new); the publisher's end-to-end flow reads the dash and the CSV's columns. No end-to-end test rates a dish: with the e2e API's 00:00 cutoff no order can be picked up (as the counter's handing out, C2); ADR 065 (*As built*) says so.
- **Bad output, and where it came from:** (1) I first ran only the changed areas' specs with `--include`; they passed while seven other specs no longer compiled (order lines built inline without the new `liked`). The full `npm test` found them; `frontend-testing` now says `--include` compiles only what it names (improvement 29). (2) `likedText` kept a `?? 0` for a share it is never called without: the coverage report showed the branch, and the template now hands it the share through `@let`. (3) The first end-to-end runs failed at once with *Cannot find module '@axe-core/playwright'*: this machine's `node_modules` predated #158; `npm ci` fixed it, and `frontend-testing` says to run it after a pull that changed the lock. (4) Disabling the thumbs while a rating saves would drop the focus from the button just pressed; they are `aria-disabled` and ignore presses instead, written into `angular-frontend` rule 12 and `DESIGN.md` (*Conventions*).
- **Skill change:** `frontend-testing` (*Context*: `--include` compiles only what it names; `npm ci` after a changed lock; the counts), `angular-frontend` (rule 12's exception; *Context*: `rateDishes`, the order page's rating, the period report's *Liked*).

### 105 · 2026-12-09 · The Sprint 7 review's fixes (Sprint 7 item 6)

- **Asked:** "run the code-review skill for the Sprint 7 end" (M1; entry in `REVIEW.md`, #161), then the fixes after the merge.
- **Skills:** `code-review` (the review); the fixes, each a few lines, done directly (D26) with the testing skills' conventions: `unit-testing`, `integration-testing`, `frontend-testing`.
- **Result:** 0 Critical, 2 Major, 2 Minor, all fixed with a test that failed first: the order's confirmation sent without the request's token (D63); route 30 counts only ratings on picked-up orders (R31 after an R27 undo; README §5 and ADR 065 updated); the cart's checkout drops a queued save (R28); the scanner stops the camera when the decoder fails to load (D64). 1497 tests (980 unit, 517 integration), 100 %: 2786/2786 lines, 908/908 branches; Newman twice on one fresh database, 419 requests, 963 assertions; 1377 specs in 74 files. Item 11 ticked in README §12 after M1's live check with real email on 9 Dec.
- **Bad output, and where it came from:** (1) `FakeEmailSender` ignored its token while both real senders let the caller's own cancellation through, so no handler test could see finding 1: a fake that hides behaviour. It now throws for a cancelled token. (2) The `code-review` skill's *Context* still listed three aggregates (`MenuItems`, `DailyMenus`, `Orders`) and neither the forecasting project nor `tools/`, so a review following it would skip `Accounts`, `Carts` and `Ratings` unless the caller named them, as this one did.
- **Skill change:** `code-review` (*Context*: the six aggregates, `Common/Auth` and `Common/Email`, `CampusCanteen.Forecasting`, `tools/`); `integration-testing` and `frontend-testing` (*Context*: the counts).

### 106 · 2026-12-12 · SYNTHETIC ratings in the seed (Sprint 8 item 3, step S1, R31, D65)

- **Asked:** "start S1" (M5): the Seed tool gives picked-up orders thumbs up or down, a different liked share per dish, so the period report's *Liked* has data in every seeded database.
- **Skills:** `ml-forecasting` (the Seed tool), `unit-testing` (the tests' conventions).
- **Result:** `SyntheticRatings` (rated about 40 %, thumbs up by the dish's share) on its own `Random` (`StreamFor(seed)`); `SeedDish.LikedShare` (0.62, 0.84, 0.71, 0.88); the `Seeder` rates each day's picked-up orders through `DishRating.Rate` an hour after their window and adds them in the day's save; one more SYNTHETIC summary line. 8 new tool tests (28): 6 for the helper, 2 that seed a week into a temporary SQLite file. Checked by hand, SYNTHETIC, seed 42, 26 weeks: all 50,116 order lines the same as before the change, two runs gave the same 18,402 ratings (75 % thumbs up), each dish within 0.003 of its share, and route 30 as the manager gave every dish a liked share. 1505 tests; coverage unchanged at 100 % (no code in its scope changed).
- **Bad output, and where it came from:** (1) The first seeding tests seeded two weeks in each of three tests, four databases, 27 s for the tool tests; one week each and the two read checks as one test brought them to about 11 s. (2) Part of the change was written by script (Python, `sed`), which the clock hook (`PostToolUse` on `Edit`/`Write`) never sees; the hook's script was then run by hand over every changed file, and the clock check over `src/` and `tools/`: clean. (3) This entry was first left out, because the plan said an entry is only for wrong output; the log's own rule is an entry for every `SKILL.md` change, and rule 16 changed.
- **Skill change:** `ml-forecasting` rule 16 (the seed's ratings, and a new rule: any random draw added after the orders goes on its own stream, or the same seed stops giving the same orders and §10.6's Evaluate numbers no longer match) and *Context* (`SyntheticRatings`, the two new test classes).

### 107 · 2026-12-12 · Ratings beside Dishes and Forecast (Sprint 8 item 4, step S2, R31, D65)

- **Asked:** "do S2" (M5): the last 30 days' liked share beside each dish on *Dishes* and on *Forecast*'s *Per dish*, from route 30, with no API change. (Entry 106 is S1's, #165.)
- **Skills:** `angular-frontend`, `frontend-testing`.
- **Result:** `liked.component.ts` (`likedText`, moved out of the period report with its `$localize` ids, and `cc-liked`, the text or the dash heard as *Not rated*), used by the period report, Dishes and Forecast; `recent-likes.ts` (`recentLikes()`: the canteen's today from `CanteenClockStore.load()`, then route 30 for `[today − 29, today]`, a map by dish; empty until it answers and when it fails, no banner; `takeUntilDestroyed`). Dishes: *Liked (30 days)* after *Price*, the editor's row spanning 7 columns; Forecast: the same column right after *Dish* in *Per dish*, its own column rather than a second line in the sticky name cell, which would widen that column or be cut short on a phone. One new text, `@@manage.liked30`, in ro and fr (776 each). 1396 specs in 76 files (19 new, `src/testing/recent-likes.ts` for the side read); the new files at 100 %; the end-to-end run green (67, 2 skipped), axe included. Looked at on a copy of S1's SYNTHETIC database (26 weeks, 18,402 ratings) with two menus published ahead: 360 and 1440 px, English and Romanian, the page never wider than the screen.
- **Bad output, and where it came from:** (1) A spec of Romanian numbers called `likedText(…, 'ro')` and failed with NG0701: the locale's data is registered only by `main.ts`, so a spec registers it itself (`registerLocaleData(localeRo)`, as `kpi.component.spec.ts` does). (2) I added a spec of the editor's `colspan` that an existing one already checked (it then failed at 6); the old one now says 7 and mine went. (3) The temporary shots script signed in with `fillSignIn` after setting Romanian, whose labels are not *Email* and *Password*; it signs in in English first and then sets the language.
- **Skill change:** `angular-frontend` (*Context*: `liked.component.ts`, `recent-likes.ts`, Dishes' and Forecast's new column, the period report through `cc-liked`), `frontend-testing` (*Context*: `src/testing/recent-likes.ts` and how a page spec answers the side read, `registerLocaleData` before another locale's numbers, the counts).

### 108 · 2026-12-12 · An end-to-end test that rates a dish (Sprint 8 item 5, step S3)

- **Asked:** "do S3" (M5): a second Playwright run against an API whose cutoff is 23:59, where one flow publishes today's menu, orders, scans, picks up and rates today's order and reads *Liked* in the period report (ADR 065's gap). Numbered 108 because S1 (106) and S2 (107) are in open PRs.
- **Skills:** `frontend-testing`.
- **Result:** `playwright.late.config.ts` (its own `webServer` with `Canteen__OrderCutoffLocal=23:59`, `reuseExistingServer: false` for the API, `E2E_LATE_DATABASE` deleted by the shared `e2e/global-teardown.ts`, its own `test-results-late` and `playwright-report-late`), `npm run e2e:late`, a CI step after `npm run e2e`; `e2e/support/camera.ts` (`fakeCamera` and `ticketSvg`, moved out of `qr-ticket.e2e.ts`); `e2e-late/rate-a-dish.e2e.ts` (fails if today is closed, skips after 23:45; adds its dishes to today's menu when a database already has one). Green twice on a fresh database and twice on one kept database (the update path), the main run unchanged.
- **Bad output, and where it came from:** the *Liked* cell's text carries the template's spaces around it (" 100 % of 1 rating "), so the first run's anchored pattern failed; the pattern now allows them. Nothing in the skill was wrong.
- **Skill change:** `frontend-testing` (*Context*: the late run, `e2e-late/`, `support/camera.ts`).

### 109 · 2026-12-12 · HTTPS outside Development (Sprint 8 item 9, step F1, the teacher's review MAJ-01, D69)

- **Asked:** "lets do F1" (M5): outside Development, plain HTTP redirected to HTTPS, HSTS, an always-`Secure` sign-in cookie, and forwarded headers only from configured proxies; Development unchanged. Numbered 109 because 106 to 108 are in open PRs (#165 to #167).
- **Skills:** `integration-testing` for the tests; the API change (a setup class, two lines in `Program.cs`, the cookie's policy) done directly (D26).
- **Result:** `Common/HttpsSetup.cs` (`RequiresHttps`: `Security:RequireHttps` or everywhere but Development; `AddCanteenHttps`: HSTS 180 days, the redirect's port, forwarded headers from `KnownProxies` / `KnownNetworks` only; `UseCanteenHttps`, first in the pipeline); `AddCanteenAuth(requireHttps)`; `appsettings.json` (`Security`, `HttpsRedirection:HttpsPort` 443, `ForwardedHeaders` off); the tests' base factory sets `Security:RequireHttps=false`, and `CanteenApiFactory.HttpsAsDeployed` clears it. 6 integration tests in `Common/HttpsTests` (523 in all, 1503 tests); coverage 100 % unchanged; Newman twice on one fresh database (419 requests, 963 assertions); the end-to-end tests unchanged.
- **Bad output, and where it came from:** the first run's redirect test got 200: `UseHttpsRedirection` does not read `HttpsRedirection:HttpsPort` from configuration (only `HTTPS_PORT(S)` and the server's addresses), so with the port in `appsettings.json` alone it logs a warning and redirects nothing. The port is now bound into `HttpsRedirectionOptions`, and a test proves the redirect, as the plan asked.
- **Skill change:** `integration-testing` (*Context*: the base factory's `Security:RequireHttps=false`, the Production host with `HttpsAsDeployed`, how to send a request from a given address; the count).

### 110 · 2026-12-12 · ESLint on the frontend, every subscription torn down (Sprint 8 item 9, step F2, the teacher's review MAJ-02, MIN-04, D69)

- **Asked:** "do F2" (M5): ESLint with angular-eslint in CI, passing with no error or warning; every component subscription torn down with one pattern; the review's naming findings. Numbered 110 because 106 to 109 are in open PRs (#165 to #168).
- **Skills:** `angular-frontend`, `frontend-testing`.
- **Result:** `eslint.config.mjs` and `npm run lint` (`--max-warnings 0`), a CI step after the install; the first run's 56 problems fixed in the code (ADR 069, *As built*, F2, lists them), no recommended rule off; 47 subscriptions in 22 components with `takeUntilDestroyed(this.destroyRef)`; the names and the two five-parameter functions fixed. 1379 specs (2 new: leaving Dishes and Today cancels their open requests); the build, the translations and the end-to-end tests unchanged.
- **Bad output, and where it came from:** the skill had no lint and no teardown rule, so 22 components subscribed in four styles, 7 non-null assertions hid values that could be missing before a load, and nothing checked templates for accessibility rules beyond axe in the end-to-end run. Two configurations I tried first did not work: a per-file override of the selector rule (two files hold element and attribute components side by side), and `ng-content` as a label's control (the rule looks only at elements); each attribute selector and `cc-field`'s label now say why on their own line. `@eslint/js` is no longer a dependency of ESLint 10 and had to be added.
- **Skill change:** `angular-frontend` (rule 9: every subscription ends with its component, the pattern and the stores' exception; *Context*: the lint setup and its conventions; *Done when*: `npm run lint`), `frontend-testing` (*Context*: testing teardown with `request.cancelled`; the count).

### 111 · 2026-12-12 · Dependency scanning and the coverage on every run (Sprint 8 item 9, step F3, D69)

- **Asked:** "do F3 in similar manner" (M5), the teacher's review's MAJ-02 (no dependency scanning) and action 4 (coverage visible from outside).
- **Skills:** none covers CI or Dependabot: done directly (D26, a small one-off task).
- **Result:** `.github/dependabot.yml` (NuGet, npm, GitHub Actions; weekly, grouped, a 14-day cooldown; never `@playwright/test` alone, a major Angular version or FluentAssertions 8); CI fails on a high or critical vulnerability in either ecosystem (NuGet's output grepped, `npm audit --omit=dev`); both coverage summaries on every run's summary page and the frontend's HTML report uploaded as `frontend-coverage-report`. Locally on 12 Dec: no vulnerable NuGet package, no high or critical npm one; the one moderate `css-what` finding (a build tool) fixed in the lock by `npm audit fix`. `npm run build` and `npm test` (1377 specs) pass on the new lock; the backend's 1497 tests at 100 %, the summary built by ReportGenerator 5.6.1.
- **Bad output:** none.
- **Skill change:** `frontend-testing` (*Context*: coverage also as `json-summary`, shown on the run's page and uploaded; CI's audit step).

### 112 · 2026-12-12 · The report readers: their own tests, then named projections (Sprint 8 item 9, step F4)

- **Asked:** "lets move onto F4" (M5), the teacher's review's MIN-01 (`EfPeriodReportReader` without tests of its own) and MIN-06 (three reader methods of 52 to 57 lines).
- **Skills:** `integration-testing` (the tests), `efcore-sqlite-repositories` (the projections).
- **Result:** first, a commit of tests alone, green on the old code: `EfDailyReportReaderTests`, `EfPeriodReportReaderTests`, `EfStudentOrdersReaderTests` (11), each pinning every figure and the SQL commands sent (`CountedReads`). Then the readers split into named projections (`MenuOn`, `ServedDishes`, `RatingsPerDish`, `Matching`, `NewestFirst`, `AsRows`) and two counts the day and period reports share (`ReportQueries.Demand`, `TurnedAway`); no method over 30 lines. Every figure unchanged; the only test change is the period report's round trips, 7 → 4, since its days and dishes are now built from one read of each count. 1508 tests, 100 % (2786/2786 lines, 908/908 branches); Newman twice on one fresh database, 419 requests, 963 assertions, 0 failures.
- **Bad output, and where it came from:** the long methods grew one figure at a time (turned away in Sprint 5, ratings in Sprint 7), each added as one more query in the same method, and the period report read the demand twice, once for its days and once for its dishes. The `efcore-sqlite-repositories` skill said what a reader reads, never how long a method may be or how its queries are named.
- **Skill change:** `efcore-sqlite-repositories` (*Read interfaces*: a reader method over ~30 lines is split into named projections, counts read once, round trips pinned by the reader's test; *Context*: `ReportQueries` and the readers' round trips); `integration-testing` (*Context*: the readers' tests, `CountedReads`, 528 tests).

### 113 · 2026-12-12 · Parameter records, CancelOrder split, Async names, one type per file (Sprint 8 item 9, step F5)

- **Asked:** "now do F5 the same way" (M5), the teacher's review's MIN-05 (methods of 6 to 8 parameters, `CancelOrderHandler.HandleAsync` at 53 lines) and its naming notes (`SetStatus` without `Async`, two files with a second type, very short parameter names).
- **Skills:** `cqrs` (handlers and domain), `unit-testing` and `integration-testing` (the callers in the tests, the drift guard).
- **Result:** first, a commit with the model-drift test alone (`ModelMatchesMigrationsTests`), green on `main`. Then:
  - **The constructors EF Core uses** (`MenuItem` 7, `PendingRegistration` 7, `Account` 6, `DishRating` 6) keep at most 5 bindable parameters, the rest set in an object initialiser. `Order`'s and `Cart`'s domain-only constructors lost their list parameter, the lines added afterwards.
  - **New records:** `PendingRegistration.Start(NewRegistration, now, policy)`, `OrderConfirmationEmail.Create(Confirmation)` (its HTML part through a private `HtmlParts`), and `UpdateOrderHandler`'s private `PlannedChange`. `GetDemandForecastResponse.From` takes the target days, which `GetDemandForecastDayResponse.ForTargets` builds.
  - `MenuItem.Create` lost `isActive`: only tests passed `false`, and they now use `SetActive(false)`.
  - **Handlers split:** `CancelOrderHandler` into `LoadOwnOrderAsync`, `ReleaseToMenu` and `SaveAsync`; also `PlaceOrderHandler.AddAndSaveAsync` and `UpdateOrderHandler.CheckChangeAsync`.
  - **Naming:** `SetStatusAsync`; `ISoldOutLog`, `IForecastLog`, `ISignInThrottle`, `AllergenList` and `EmailOptionsCheck` each in its own file. `to` → `recipient` for an email address (route 34 keeps `?to=` through `[FromQuery(Name = "to")]`), `me` → `meGroup`, `ai` → `aiOptions`.

  The model is unchanged (the drift test). 1498 tests, 100 % (2829/2829 lines, 910/910 branches). Newman twice on one fresh database, 419 requests, 963 assertions, 0 failures.
- **Bad output, and where it came from:** the `cqrs` skill capped complexity (D22) but said nothing of a method's parameters, its length, a `Task` method's name or a file's second type. Each factory and email helper grew one parameter per feature (a description, allergens, a language), and nothing stopped it.
- **Skill change:** `cqrs` rule 12 (*Shape*: at most 5 parameters, with the records to use and the two exceptions; EF's constructors and the drift test; a handler method under ~35 lines; `Async`; one interface or class per file; names that say what they hold, wire names kept); *Context* (`Start(NewRegistration, …)`, `Create(Confirmation)`, `MenuItem.Create`). `integration-testing` *Context* (the drift guard, 518 tests).

### 114 · 2026-12-12 · The email adapters and the repositories: a test class each (Sprint 8 item 9, step F7)

- **Asked:** "lets do f7 since it overlaps the least" (M5), the teacher's review's MIN-01 (`GmailApiEmailSender`, `PickupFolderMailbox`, `EfDailyMenuRepository` and others reached only through the endpoints' tests).
- **Skills:** `integration-testing` (the adapters against `TestGmailApi`, `TestSmtpServer` and a temporary folder; the repositories on in-memory SQLite), `unit-testing` (`EmailedCode`, Evaluate's `Report`).
- **Result:** measured first with the coverage scope widened to Infrastructure, the email adapters and Evaluate (a scratch copy of `tests/coverage.runsettings`, never committed): Gmail 92/99 lines and 28/32 branches, SMTP 49/54 and 19/22, the pickup folder 44/46 and 12/18, the five repositories 80 to 87 % of lines, `Report` 0 %. Then a class per file: `GmailApiEmailSenderTests` (20), `SmtpEmailSenderTests` (8), `PickupFolderMailboxTests` (7), `EfMenuItemRepositoryTests`, `EfDailyMenuRepositoryTests`, `EfCartRepositoryTests`, `EfAccountRepositoryTests`, `EfOrderRepositoryTests` (63), `EmailedCodeTests` (12), `ReportTests` (6). After: Gmail, the five repositories, `EmailedCode` and `Report` 100 % of lines and branches; SMTP every branch, 48/54 lines (its timeout catch races MailKit's own timeout of the same second, and the catch around QUIT is unreachable because MailKit swallows QUIT's failures itself); the pickup folder every line, 17/18 branches (the compiler's null check on a `Match`, which is never null). `TestSmtpServer` gained `RefusingMessages()` and `DroppingTheLineAtQuit()`, and `Infrastructure/TestLogger<T>` reads what an adapter logged. No production change: no test found a bug. 1613 tests; the gate stays 100 % (2786/2786 lines, 908/908 branches).
- **Bad output, and where it came from:** nothing measured these files. The gate covers the domain and the handlers, and the `integration-testing` skill asked for tests per slice, so an adapter's or repository's untested branch (a token answer with no token, an error body that is not Google's shape, `UpdateAsync` on a detached entity, a missing id on delete) stayed invisible.
- **Skill change:** `integration-testing` (rule 8: each adapter and repository has its own class covering every method, its failures, conflicts, UTC and the test clock, and a branch no test can reach reliably is named in the PR; *Context*: the new classes, `TestLogger`, the SMTP server's two new modes, 615 tests); `unit-testing` (*Context*: `EmailedCodeTests`, `ReportTests` and its `SharedConsole` collection).

### 115 · 2026-12-13 · The wallet's routes, the counter's top-up and payout, the takings (Sprint 8 item 1, step W2, D66)

- **Asked:** "start W2" (M1), after choosing Claude's definition of the takings: per menu day, `takenWallet` (what wallet orders not cancelled still hold), `takenCounter` (`AtCounter` orders picked up), `refunded` and `keptFromNoShows`; top-ups and payouts are not takings.
- **Skills:** `cqrs` (the `Wallets` resource, the reports' takings, `TopUpRange` and the two read interfaces), `efcore-sqlite-repositories` (`EfWalletHistoryReader`, `EfTakingsReader`), `unit-testing`, `integration-testing`, `postman-newman` (the `Wallets` folder, the reports' takings).
- **Result:** routes 43 `GET /me/wallet`, 44 `POST /wallets/top-ups` and 45 `POST /wallets/payouts`; `takings` in routes 17 and 30 (per day and in the totals); R34; UC-32 to UC-34; `Wallet.InvalidTopUp` and `Wallet.InvalidPage`. No model change. 1798 tests, 100 % (3157/3157 lines, 1034/1034 branches, 43 handlers); Newman twice on one fresh database, 450 requests, 1037 assertions, 0 failures. ADR 066's "routes 29 and 30" corrected to 17 and 30.
- **Bad output, and where it came from:** two. (1) The first full run failed W1's `EfWalletRepositoryTests` now and then: `GetByStudentIdAsync` included the ledger with no order, and SQLite returned a charge before the top-up it followed, though `Wallet.Entries` promises oldest first; the skill said only "`Include` the children". (2) `EfTakingsReader`'s first draft wrote a query expression over parameters named `from` and `to`; `from` is a keyword there, and the build failed with CS1525.
- **Skill change:** `efcore-sqlite-repositories` (an ordered `Include` when the domain promises an order; readers with `from` and `to` in method syntax; *Context*: the two readers, decimal sums in SQL, the ordered ledger); `cqrs` *Context* (the `Wallets` resource, the takings, `TopUpRange`, the read interfaces, three rows of rules); `unit-testing` *Context* (the two fakes); `integration-testing` *Context* (699 tests, the W2 classes, 192 route cases, the clock between a wallet's entries); `postman-newman` *Context* (eleven folders, `Wallets`, its variables, 383 / 450 / 1037).

### 116 · 2026-12-13 · The payments UI: the wallet, Pay with, the counter's desk, the takings (Sprint 8 item 1, step W3, D66)

- **Asked:** "start W3" (M1), after choosing to leave top-ups and payouts by day out (Claude's recommendation).
- **Skills:** `angular-frontend`, then `frontend-testing`. The small backend part (two fields on two read projections) was done directly (D26).
- **Result:** routes 16 and 27 give each order's `payment` and `total` and each line's `unitPrice`: the plan's order page and counter rows needed them and no route had them; no model change. The *Wallet* page (`/wallet`), *Pay with* on the ticket (`WalletStore`, `CartStore.payment`, `due`), the order page's payment, the counter's *Payment* column, *Top up* and *Pay out* (`cc-wallet-desk`), `cc-takings` on Today and in both reports, the days' four amounts, the CSVs; 81 texts more in Romanian and French (857). 1799 tests, 100 % (3159/3159 lines, 1034/1034 branches); Newman twice on one fresh database, 450 requests, 1039 assertions; 1472 specs in 80 files; the new end-to-end flow `wallet` on the desktop and the phone.
- **Bad output, and where it came from:** three. (1) *Save changes* was disabled whenever the balance had not been read, even for a change that only gives money back; found reading the code again, before its spec. (2) At 360 px the wallet's history showed *When* and *What* and the amount was off the frame; found in the shots. (3) The new read of the balance failed 165 specs, most in files that had nothing to do with it.
- **Skill change:** `angular-frontend`: rule 1 (a hint never blocks on what was not read), rule 13 (the column people open the page for is in view on a phone) and *Context*. `frontend-testing`: *Context* (a page's new side read, the fakes, the flow, counts). `integration-testing`, `postman-newman`: counts. Improvements 31 and 32.

### 117 · 2026-12-13 · The top-up by card: Stripe's test mode and a fake provider (Sprint 8 item 1, step W4, D67)

- **Asked:** "start W4" (M1), with no Stripe keys yet: built on the fake provider; M1 then checked it on Stripe's test page with a test card and the Stripe CLI, and it worked.
- **Skills:** `cqrs`, `unit-testing`, `integration-testing`, `postman-newman`, `angular-frontend`, `frontend-testing`.
- **Result:** routes 46 `POST /me/wallet/card-top-ups`, 47 `POST /payments/stripe/webhook` and 48, the fake's checkout page (Development only); R35, UC-35; `IPaymentProvider` with three adapters, all reading events through one `StripeEventReader`; `Stripe.net` 53.2.0; *Top up by card* on the *Wallet* page, in three languages (866 texts). No model change. `Stripe:Mode` picks the provider instead of the keys being there (ADR 067, *As built*): with keys stored, the tests of that machine would have opened real checkouts. 1899 tests, 100 % (3245/3245 lines, 1068/1068 branches, 45 handlers); Newman twice on one fresh database, 463 requests, 1074 assertions; 1484 specs in 83 files; one end-to-end test more, on the desktop and the phone.
- **Bad output, and where it came from:** two. (1) A body over the webhook's limit answered 413 with no `code`, against README §7; every test passed, since the integration tests' server does not enforce the limit, and only `curl` against the running API showed it. (2) The end-to-end test looked for `getByRole('status')`, which is also the page's *Loading*; it failed on both projects.
- **Skill change:** `cqrs`: a route that reads the body itself (`BindAsync`, the size limit, the `curl`), and *Context*. The other five: *Context*. Improvement 33.

### 118 · 2026-12-14 · The profile's API: profile, export, deletion, the administrator's students (Sprint 8 item 2, step P1, D68)

- **Asked:** "start P1" (M1). M1 ran the migration `AddProfile` (`Accounts.PreferredLanguage`, `Accounts.HiddenAllergens`) from Claude's description.
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`.
- **Result:** routes 49 to 54 (`GET`/`PUT /me/profile`, `GET /me/data`, `DELETE /me`, `GET /accounts/students`, `PUT /accounts/students/{id}`); R36 (the profile), R37 (the deletion), R18 widened to students; UC-36 to UC-39; `PlaceOrder`'s and `SendPasswordResetCode`'s emails in the stored language. Deleting removes only the account row: orders, ratings and the wallet already have no foreign key to it, and the cart and reset cascade. An existing wallet is saved under its `Version` with the removal, so a top-up racing the deletion conflicts instead of landing in a wallet nobody owns. 2024 tests, 100 % (3478/3478 lines, 1150/1150 branches, 51 handlers); Newman twice on one fresh database, 517 requests, 1188 assertions.
- **Bad output, and where it came from:** two. (1) `Account.ChangeProfile` first returned the checked language as a `Result<string?>`; a kept language is `null`, and `Result<T>` refuses a `null` value, so every change that left the language out threw (the domain tests found it at once). It now checks and changes in two steps. (2) `DeleteMyAccount`'s endpoint took its body by inference, and minimal APIs refuse an inferred body on `DELETE` at startup: every integration test failed at the host's start, not only the route's.
- **Skill change:** `cqrs`: a `DELETE` (or `GET`) with a body names it `[FromBody]`, and *Context*. The other four: *Context*. Improvement 34.

### 119 · 2026-12-14 · The profile's pages: Me as the profile, the staff profile, the administrator's students (Sprint 8 item 2, step P2, D68)

- **Asked:** "start P2" (M1). No migration.
- **Skills:** `angular-frontend`, `frontend-testing`.
- **Result:** Me is the profile (name, allergens kept on the account, the language saved with the emails' language said, *Download my data*, *Delete my account* in a password dialog with the API's refusals); `AllergenFilterStore.follow()` reads the account's allergens once per sign-in and saves each change in order; the language switch saves the language when signed in; a *Profile* page in every staff area's rail; the administrator's *Students* (`/admin/students`: paged search, deactivate and reactivate); the sign-in page's `?reason=deleted`. Specs: 1540 in 88 files (56 new); end to end, 77 runs and 2 skipped in Edge: `profile.e2e.ts` (3 tests, desktop and phone) and 4 more routes in the accessibility flow; ro and fr texts (918 each).
- **Bad output, and where it came from:** none from the skills; two decisions within the plan: the app does not switch its language at sign-in to the stored one (shared e2e staff accounts would then open in another language; the stored language serves the emails, D68), and the Students list has no CSV (paged, students' names, nothing the administrator plans needs it).
- **Skill change:** `angular-frontend` and `frontend-testing`: *Context* only. Shots in Romanian and French at 360 and 1440 px (Me, the delete dialog with a refusal, Students, the staff profile) found nothing to fix.

## Skill improvements (before → after)

*Filled in when a skill produces wrong output and we fix the skill: the rule before, the bad output it produced, the rule after, and the result of the re-run.*

### 1 · `cqrs`: check cross-aggregate rules before changing the aggregate

**Before** (rule 1 as first written):

> A command handler loads aggregates through repository interfaces, calls domain methods, checks cross-aggregate rules, calls the repository (…), then calls `unitOfWork.SaveChangesAsync` exactly once, last.

**Bad output it produces.** Followed literally, `UpdateMenuItemHandler` calls `item.Update(name, …)` first and checks the unique name (R12) after. The in-memory repository returns the live stored instance, so the rename is applied before the check rejects it. Reproduced in a scratch copy with that order:

```text
PUT /api/v1/menu-items/{pasta}  {"name":"Soup"}   →  409 MenuItem.DuplicateName
GET /api/v1/menu-items/{pasta}                    →  name = "Soup"        (the refused rename was applied)
GET /api/v1/menu-items                            →  ["Soup", "Soup"]    (R12 broken)
```

**After** (rule 1 now):

> 1. loads aggregates; 2. checks cross-aggregate and clock rules **before** calling any domain method that changes an aggregate (the in-memory repositories hand out the live stored instance, so a change made before a rejected check would stay applied; a domain *factory* changes nothing stored and may run first); 3. calls the domain methods; 4. calls the repository; 5. saves exactly once, last.

**Re-run** (the generated `UpdateMenuItemHandler`, which checks first):

```text
PUT /api/v1/menu-items/{pasta}  {"name":"Soup"}   →  409 MenuItem.DuplicateName
GET /api/v1/menu-items/{pasta}                    →  name = "Pasta"       (nothing changed)
GET /api/v1/menu-items                            →  ["Pasta", "Soup"]
```

The same run added two conventions the first version left open:
- **Endpoint mapping:** it lives on the request (`ToCommand()`, `ToCommand(id)`, `ToQuery()`), so every endpoint is two statements at complexity 2.
- **A rule shared by two handlers:** it is one static helper in `Features/<Resource>/Shared/`, and it leaves `Guid.Empty` ids to the domain, so `DailyMenu.MenuItemRequired` (400) still wins and the Postman codes don't change.

### 2 · `efcore-sqlite-repositories`: child relationships must be required

**Before** (mapping rule 4 and its example, as first written):

> `HasMany(m => m.Entries).WithOne().HasForeignKey("DailyMenuId").OnDelete(DeleteBehavior.Cascade)`

**Bad output it produces.** The generated `DailyMenuConfiguration` followed the rule. A shadow foreign key is nullable by default, so the relationship was *optional*. The EF check showed it:

```text
dropping salad and the second slot saves     ok
their rows are gone                          FAIL
     entry row: dish=soup  DailyMenuId=01a18389-70e3-…
     entry row: dish=salad DailyMenuId=NULL        (orphan kept, not deleted)
     DailyMenuId nullable in model: True
children cascaded                            FAIL  (the orphan survives the menu's delete)
```

A dish removed from a menu would stay in `DailyMenuEntries` forever, with no menu.

**After** (rule 4 now):

> `HasMany(m => m.Entries).WithOne().HasForeignKey("DailyMenuId").IsRequired().OnDelete(DeleteBehavior.Cascade)`, with **`.IsRequired()` mandatory**: a shadow foreign key is nullable by default, which makes the relationship optional; a dish or slot removed from the menu then stays in its table with `DailyMenuId = NULL` instead of being deleted, and survives the menu's cascade delete.

The example in the skill was fixed the same way, and a new *Done when* item checks for rows left with a `NULL` `DailyMenuId`.

**Re-run** (configuration regenerated from the fixed skill, local `canteen.db` deleted once because `EnsureCreated` never alters an existing schema):

```text
     entry row: dish=soup DailyMenuId=01a18389-fe8a-…
     DailyMenuId nullable in model: False
their rows are gone                          ok
children cascaded                            ok
ALL PASSED (19/19)
```

### 3 · `unit-testing`: the coverage filter must not drop the handlers

**Before** (the coverage section as first written):

> `tests/coverage.runsettings` (coverlet) includes `[CampusCanteen.Domain]*` and `[CampusCanteen.Api]CampusCanteen.Api.Features.*Handler`.

**Bad output it produces.** The generated runsettings used those two filters. All 189 tests passed and the report looked healthy, but it measured **only the domain**:

```text
Assemblies: 1                         (CampusCanteen.Api missing)
Line coverage: 97%   Branch coverage: 98.1%
handler classes in the report: 0 of 11
```

A "near 100%" number would have been reported for the handlers without a single handler line being measured.

**After:** include whole namespaces, then exclude what is not a handler:

> `<Include>[CampusCanteen.Domain]*,[CampusCanteen.Api]CampusCanteen.Api.Features.*</Include>` and `<Exclude>[CampusCanteen.Api]*Endpoint*,…*Request*,…*Response*,…*Command,…*Query,…*Handlers</Exclude>`. Never select handlers with a type pattern such as `...Features.*Handler` (async code also lives in nested state-machine types). After every run, check that the report lists both assemblies and all 11 `*Handler` classes before trusting the percentages.

**Re-run:** `Assemblies: 2`, all 11 handlers plus `DishAvailability` measured, and no endpoint, request, response, command or query type leaks in.

### 4 · `unit-testing`: unreachable code (test the guard, exclude only EF-only constructors)

**Before** (rule 7 and the exclusion rule as first written):

> Internal domain methods are covered through the aggregate root's public methods. (…) No `[ExcludeFromCodeCoverage]` to hide reachable code.

**Bad output it produces.** With the filter fixed, the measured gaps were all code that no test following those rules can reach:

```text
DailyMenuEntry.cs:65-67   [branch 1/2]  if (CanChangeTotal(total).IsFailure) throw …   (guard: Update never calls it with a bad total)
PickupSlot.cs:54-56       [branch 2/4]  if (capacity <= 0 || capacity < Booked) throw … (same, for slots)
DailyMenu.cs:24-26, PickupSlot.cs:14-19 [not run]  constructors only EF Core calls
MenuItemErrors.cs:11, DailyMenuErrors.cs:30 [not run]  DuplicateId: only repositories return it
```

The rules left two bad options: delete the guards, or hide them from the report.

**After:**
- **Guard clauses** the roots make unreachable are tested **directly**, through `InternalsVisibleTo` for `CampusCanteen.Domain.Tests` only.
- **EF-only constructors** get `[ExcludeFromCodeCoverage(Justification = …)]` plus a row in README §11's exclusion table.
- **Repository-only error factories** are reachable code, tested in `<Aggregate>ErrorsTests`.

**Re-run:** 7 new tests (`DailyMenuEntryTests`, `PickupSlotTests`, `MenuItemErrorsTests`, `DailyMenuErrorsTests`), and **100%: 665/665 lines, 232/232 branches, 146/146 methods**.

### 5 · `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`: found by `code-review`

**Before:**

> *efcore:* "Error codes are **exactly** those in the interface's XML docs." (Nothing said the docs must match what the mapping can detect.)
>
> *unit-testing:* "`TestClock : TimeProvider`: a settable UTC now and `Advance(TimeSpan)`." (In `Api.Tests/Fakes/`.)
>
> *integration-testing:* "replace `TimeProvider` with a `TestClock` fixed at Monday 2 Nov 2026, 09:30."

**Bad output it produces.** The generated code passed every test, so the problems only showed up in the `code-review` run (log entry 6):

```text
1 | src/CampusCanteen.Domain/MenuItems/IMenuItemRepository.cs:29 | Minor | error handling
    "Concurrency.Conflict (409) when another request changed it since it was read"
    -> MenuItems has no concurrency token: two concurrent edits are last-write-wins, no 409
2 | tests/CampusCanteen.Api.IntegrationTests/Infrastructure/TestClock.cs:7 | Minor | test quality
    a second copy of tests/CampusCanteen.Api.Tests/Fakes/TestClock.cs (each skill run wrote its own)
```

**After:**

> *efcore:* "**The interface docs promise only what the mapping can detect.** (…) `MenuItem` has **no** token (D14): a delete by another request, or its name taken meanwhile, is a `Concurrency.Conflict`; two edits at the same time are last-write-wins. (…) Never write 'when another request changed it' for an aggregate without a token."
>
> *unit-testing:* "**One shared file for every test project**, `tests/Shared/TestClock.cs` (…) Never a copy per project: two copies drift apart." `ToCanteenClock()` becomes an `Api.Tests` extension, so the shared file references nothing from `src/`.
>
> *integration-testing:* "replace `TimeProvider` with the **shared** `TestClock` (…) never a second copy in `Infrastructure/`."

**Re-run:**

```text
Glob tests/**/TestClock.cs   ->  tests/Shared/TestClock.cs   (1 file, was 2)
IMenuItemRepository.UpdateAsync  ->  "Concurrency.Conflict (409) when another request deleted it or took its name
                                      since it was read. (...) two edits at the same time are last-write-wins."
dotnet build 0 warnings · 225/225 tests · coverage 100% (665/665, 232/232)
```

### 6 · `efcore-sqlite-repositories`: a status state machine needs a concurrency token too

**Before:**

> "7. **Concurrency token (D14):** a `Guid` shadow property `Version` on `DailyMenuEntry` and `PickupSlot`, `.IsConcurrencyToken()`. (…) on every `Added` or `Modified` entry of those two types."

**Bad output it produces.** The `Order` mapping (Sprint 3, entries 10–12) followed the rule exactly and got no token. Every test passed; the `code-review` run at the Sprint 3 end found the race:

```text
1 | src/CampusCanteen.Infrastructure/Persistence/Configurations/OrderConfiguration.cs:17 | Critical | domain invariants
    Order.Status has no concurrency token: CancelOrder (releases portions, R8) and MarkPickedUp
    can both succeed on one order -> it ends PickedUp while its portions are back in stock
```

**After:**

> "7. **Concurrency token (D14):** (…) on every entity whose concurrent writes could break a rule: **counters** a race could overshoot (`DailyMenuEntry`, `PickupSlot`); **aggregates with a status state machine**: `Order`. (…) Before mapping an aggregate, ask: can two requests read the same state and both make a change that is valid alone but wrong together? If yes, it gets a token and a two-`DbContext` test."

**Re-run:**

```text
OrderConfiguration: builder.Property<Guid>(CampusCanteenDbContext.VersionProperty).IsConcurrencyToken();
StampVersions(): entry.Entity is DailyMenuEntry or PickupSlot or Order
EfUnitOfWorkConcurrencyTests: ...OneCancelsAndTheOtherPicksItUp... passes (fails with the token removed)
dotnet build 0 warnings · 351/351 tests · coverage 100% (876/876, 304/304) · Newman 308/308 twice
```

### 7 · `frontend-testing`: the test bootstrap's package

**Before:**

> "**Specs:** `@angular-devkit/build-angular:karma` (Angular 19), `jasmine-core` ~5.6, `karma` ~6.4 with `karma-chrome-launcher`, `karma-jasmine`, `karma-jasmine-html-reporter`, `karma-coverage`; `tsconfig.spec.json`; …"

**Bad output it produces.** The setup followed the list exactly, and the first `npm test` stopped before running a single spec:

```text
Error: Module not found: Error: Can't resolve '@angular/platform-browser-dynamic/testing'
ERROR [karma-server]: Error: Found 1 load error
```

**After:**

> "**Specs:** `@angular-devkit/build-angular:karma` (Angular 19), `@angular/platform-browser-dynamic` at the **same version as `@angular/core`** (the test bootstrap imports its `/testing` entry; without it Karma stops with *Module not found*), `jasmine-core` ~5.6, …"

**Re-run:**

```text
npm install --save-dev @angular/platform-browser-dynamic@19.2.25   (= @angular/core)
npm test   ->  TOTAL: 67 SUCCESS (after the My orders fix of entry 16)
```

### 8 · `ml-forecasting`: no data is not zero demand

**Before:**

> "2. … Inside the history range, a working day with no orders is **0**; working days before the first day with orders are dropped (they are "no data", not "no demand")."

**Bad output it produces.** On a database seeded until yesterday, after today's 10:00 cutoff (so today counts as finished history), with no menu today:

```text
GET /api/v1/menu/forecast  ->  history 2026-10-13 .. 2026-11-10 (21 days)
  2026-11-16 Mon 447
  2026-11-17 Tue   0      <- today (Tue 10 Nov, no menu) entered the history as 0
```

**After:**

> "2. … Working days without orders at **either end** of the history range are dropped (no menu yet, or none today: "no data", not "no demand", D38); one inside the range is **0**. Steps are then counted from the series' own last day (`ForecastPlan.Steps(series, calendar)`)."

**Re-run:**

```text
GET /api/v1/menu/forecast  ->  history 2026-10-13 .. 2026-11-09 (20 days)
  2026-11-16 Mon 447
  2026-11-17 Tue 387      = Tue 3 Nov in the daily report (387)
```

### 9 · `ml-forecasting`: one `MLContext` per call, and only native-load failures caught

**Before** (rule 6 and the example):

> "One `MLContext` per instance (seeded) … `catch (Exception exception) when (exception is DllNotFoundException or TypeInitializationException or InvalidOperationException)`", with `_ml` kept in a field.

**Bad output it would produce.** `ForecastHandlers` registers the primary forecaster as a **singleton**, so the instance's `MLContext` would be shared by every concurrent forecast request; and an `InvalidOperationException` from a real ML.NET mistake (a wrong column name, a bad parameter) would be reported as "model unavailable" and quietly answered by the baseline, hiding the bug in the log's fallback reason.

**After:**

> "A new seeded `MLContext` **per call** … A failure to **load** ML.NET's native code (`DllNotFoundException`, `EntryPointNotFoundException`, `TypeInitializationException`, `BadImageFormatException`) is caught **here, once** … any other exception is a bug and is not caught. The ML.NET call sits behind a delegate an `internal` constructor replaces in tests."

**Result:**

```text
SsaDemandForecaster: new MLContext(seed: 0) inside FitAndPredict; catch only the four native-load types
SsaDemandForecasterTests: 7 tests (5 on real ML.NET, 2 through the seam); coverage 100 % with no exclusion
GetDemandForecastEndpointTests (Ai:Provider = MlNet): mode "ml", model "ssa-w10", 22 days, intervals; fallback logged
```

### 10 · `ml-forecasting`: a comment that counts catches names them all

**Before** (rule 6):

> "A failure to **load** ML.NET's native code … is caught **here, once**, and returned as `ForecastErrors.ModelUnavailable`: the only `catch` in the module."

**Bad output it produced.** `SsaDemandForecaster` copied the claim into its comment, but `CampusCanteen.Forecasting` already had a second catch, in `HostInfo.CpuName` (an unreadable CPU name becomes `"unknown"` for the log). The Sprint 4 review found it:

```text
1 | src/CampusCanteen.Forecasting/SsaDemandForecaster.cs:60 | Minor | error handling
    "the only catch in the module", but HostInfo.CpuName catches too (HostInfo.cs:40)
```

**After:**

> "… the forecaster's only `catch` (the module has one other, `HostInfo.CpuName`, which turns an unreadable CPU name into `"unknown"` for the log) … A comment that says how many catches exist names them all, or it goes stale."

**Re-run:**

```text
SsaDemandForecaster.cs:60  // The forecaster's only catch (the module's other one, HostInfo.CpuName, only reads the machine for the log)
dotnet build 0 warnings · 415/415 tests · coverage 100% (1096/1096, 360/360)
```

### 11 · `frontend-testing`: logic a change adds gets its own spec

**Before** (*Done when*):

> "`npm test` passes and every changed file under `src/app` has its spec changed with it."

**Bad output it produced.** The redesign (#66) rewrote `cart-panel.component.ts` and added the meal ticket's chosen-window block, a new `computed` and a new `@if`; its five old specs still passed, so the file looked covered. The Sprint 4 re-review found it:

```text
1 | frontend/src/app/features/cart/cart-panel.component.ts:59 | Minor | test quality
    the chosen-window block (start, "until" end, total, "every window full") has no spec
```

**After:**

> "… **Logic a change adds gets its own spec even when the old specs still pass:** a new `computed`, a new `@if` branch or a new value shown."

**Re-run:**

```text
cart-panel.component.spec.ts: + "the ticket sets its start large with its end and the total", + "every window full"
npm test 94/94
```

### 12 · `angular-frontend`: what grows in waits for its content

**Before** (*Context*, `motion.ts`): `countUp` only; UI5's first `arrived()` was "true on the frame after the component first renders".

**Bad output it produced.** The hero band is created before the menu loads; `arrived()` turned true at once, so when the menu came the ring and the bar were drawn at their values and nothing grew in. The specs passed (they set every input before the first render); the mid-motion shot at 1440 px showed the pans filling but the ring and the bar already full.

**After:**

> "`arrived(ready?)`, true on the frame after the component rendered with its content … content a component receives after it is created (the hero band's menu) passes `ready`, or its elements are created already full and nothing grows in."

**Re-run:**

```text
motion.spec.ts: + "given motion and content that is not there yet, when it comes, then the thing arrives on the frame after it renders"
npm test 750/750; mid-motion shot: the ring part-way round, the bar part-way across
```

### 13 · `cqrs`: a slice's name must not match a coverage exclusion

**Before** (*Slice layout and naming*):

> "Names come from the slice: `PublishDailyMenuCommand`, `PublishDailyMenuHandler`."

**Bad output it produced.** The use case "a student requests a sign-up code" became the slice `RequestRegistrationCode`. `tests/coverage.runsettings` excludes `[CampusCanteen.Api]*Request*` to leave out the request records, and the pattern matched `RequestRegistrationCodeHandler` too: the report said 100 % over 32 handlers, with the new one silently missing.

```text
grep -E "Registration" coverage/report/Summary.txt
  CampusCanteen.Api.Features.Accounts.VerifyRegistration.VerifyRegistrationHandler      100%
  (no RequestRegistrationCodeHandler)
```

**After:**

> "… A slice's name never contains `Request`, `Response` or `Endpoint` and never ends in `Command`, `Query` or `Handlers`: `coverage.runsettings` excludes those patterns, and a handler whose name matches one drops out of the coverage report without a word (EV1's `RequestRegistrationCode` became `SendRegistrationCode`)."

**Re-run:**

```text
33 handlers at 100 %; SendRegistrationCodeHandler 100 %; 2041/2041 lines, 704/704 branches
```

### 14 · `cqrs`: one instant per attempt

**Before** (rule 5):

> "Time comes from the injected `CanteenClock` (…), never `DateTime.Now` (a hook rejects it). A handler that has `CanteenClock` does not inject `TimeProvider` as well."

**Bad output it produced.** `UpdateOrderHandler` (R20) checked `CanBeChanged(clock.UtcNow, …)` when it loaded the order, then awaited the menu and the dishes, moved portions and the booking on the menu, and called `_ = order.Change(…, clock.UtcNow, …)`, with the comment "Change cannot fail here". A change that crossed the cutoff during those awaits got `Order.OrdersClosed` from `Change`, thrown away, and the menu was saved changed with the order not (Sprint 6 review, finding 1).

```text
Given_TheCutoffPassingWhileTheDishesAreRead_When_UpdatingOrder_Then_TheOrderAndTheMenuChangeTogether
  Expected order.Lines.Single().Quantity to be 1, but found 3.
```

**After:**

> "… **Read the clock once per attempt** (`var now = clock.UtcNow;` at the top of the flow) and pass that instant to every domain call that checks it (…). A result discarded with `_ =` is allowed only when every input of that call was already checked with the same values, and the comment says which check."

**Re-run:** the test passes; 359 handler tests, 2035/2035 lines, 696/696 branches.

### 15 · `angular-frontend`: the second of two chained requests

**Before** (rule 11):

> "One banner at a time per page: a success clears the last error and an error clears the last success (a private `notify(message, error = '')`). …"

**Bad output it produced.** The register page chains `verifyRegistration` and `signIn` with `switchMap` and handled one `error` for both. A sign-in that failed after the account was made said *Your account could not be created. Try again.*, which was not true; trying again answered `Account.RegistrationNotFound`, and sending the details again `Account.EmailTaken` (Sprint 6 review, finding 3).

**After:**

> "… When two requests are chained (`switchMap`) and the first one changes state, a failure of the second never says the first failed: the page knows the first succeeded (a flag set in `tap`) and says what is now true (…)."

**Re-run:** `register-page.component.spec.ts` *given the code verified, when the sign-in after it fails, then the sign-in page opens saying the account was created* passes; 1035/1035 specs.

### 16 · `angular-frontend`: an attribute with an interpolation is not marked

**Before** (rule 17):

> "In a template: `i18n="@@<area>.<page>.<what>"` on the element, `i18n-<attr>="@@…"` for an attribute (`aria-label`, `title`, `placeholder`) or a component's static text input (…)."

**Bad output it produced.** L4 turned every `[attr.aria-label]="'Edit ' + dish.name"` into `aria-label="Edit {{ dish.name }}" i18n-aria-label="@@dishes.editNamed"`. `npm run build` and `npm run i18n:check` passed; 115 specs failed with `NG0303: Can't bind to 'aria-label' since it isn't a known property of 'ul'`, because Angular binds a translated attribute that holds an interpolation as a property.

**After:**

> "**An attribute with an interpolation is never marked** (…): write a function of the value with `$localize` and bind `[attr.aria-label]` (`LABELS` in the manager's components, `deactivateNamed` on the staff page). **A plural is a whole message:** (…)."

**Re-run:** the 18 names became `LABELS` functions with named placeholders (`{$name}`, `{$day}`, `{$time}`); 1101/1101 specs.

### 17 · `angular-frontend`: numbers and limits in the language

**Before** (rules 3 and 17):

> "Exception: a code whose API `detail` already says what to do and carries a limit the API sets (…) keeps the detail, so the UI never hardcodes the limit." Rule 17 said nothing about how a number is written.

**Bad output it produced.** The accuracy's KPI tiles read *6.3* in Romanian and French, where *6,3* is right, and `Report.PeriodTooLong` showed the API's English *The period cannot exceed 92 days.* on a Romanian page; `Forecast.NotEnoughHistory`'s message wrote *at least 5* itself, while the API's minimum is its own setting (the accuracy needs 5 to 20).

**After:**

> Rule 3: "… Where the UI must say it in the language (D57), the message goes into `numbered` with the numbers read from the detail, falling back to the detail when they cannot be read (…); the message never writes the number itself." Rule 17: "**Every number the UI writes follows the locale:** `formatNumber(value, LOCALE_ID, …)` or the `ron` pipe, never `${value}` or `{{ value }}` for a number that can have decimals (…)."

**Re-run:** `kpi.component.spec.ts` *given a value with a decimal, when shown, then it is written in the locale* reads *6,3* under `ro`; `api-error.spec.ts` words both codes with the API's numbers and falls back to the detail; 1110/1110 specs.

### 18 · `cqrs`: a list element in a request body is a value type

**Before** (rule 7): nothing about the elements of a list in a request body. `MenuEntryRequest` and `PickupSlotRequest` were value types with a comment saying why, but the rule lived only in those comments.

**Bad output it produced.** `SaveCartLineRequest` came out as a `sealed record` class, as `PlaceOrderLineRequest` is. `{"lines": [null]}` reached `SaveCartRequest.ToCommand` as a null reference and answered 500 `Server.Unexpected`.

**After:**

> "**A list element in a request body is a `readonly record struct`** (`MenuEntryRequest`, `SaveCartLineRequest`): a `null` element then fails JSON binding (400 `Request.Malformed`); as a class it reaches `ToCommand` as a null reference, a 500."

**Re-run:** `SaveCartEndpointTests` *given a null line, when saving a cart, then 400 Malformed* passes; 416/416 integration tests.

### 19 · `angular-frontend`: a delayed save goes before a reload

**Before** (rule 10): "Root-level state only in `core/state/`: the cart (`CartStore`). `localStorage` only from a store there, wrapped in `try`/`catch`. (…)" Nothing about a store that saves to the API later than the change.

**Bad output it produced.** C2's `CartStore` saved 500 ms after the last change, and sign-out sent a waiting save first, but the language switch did not: `languages.e2e.ts` added a dish, opened Profil and chose French within half a second, the reload dropped the waiting save and the French menu showed *Ajouter au ticket* (desktop and phone). With the switch sending the waiting save first, the test still failed once in four runs: the save had already gone out, `saveNow` found nothing waiting and the reload cancelled the request on its way.

**After:**

> "**A store that saves to the API after a delay** (the cart, D60) sends a save still waiting, and waits for one on its way, before anything that ends the page or the sign-in: signing out and the language switch's reload go through `saveNow()` first (…)."

**Re-run:** `cart.store.spec.ts` *given a save on its way, when saving now, then it answers only once that save has answered* and `language-switch.component.spec.ts` *given a cart change waiting to be saved, when pressing Română, then the cart is saved first and the page reloads after* pass; the e2e suite passed twice on one database, the languages test included.

### 20 · `integration-testing`: a stock test within the share

**Before:** nothing about R29: a sold-out test asked 11 of a menu's 10 portions.

**Bad output it produced.** With R29 those tests answered 422 `Order.TooManyPortions`. Giving them a factory with the share at 100 % was not enough: an order may never hold more than the dish's total, so *11 of 10* is still refused before the stock is checked.

**After:**

> "**The share of a dish (R29, D61):** (…) A test about stock (R4) or the demand turned away (R19) that needs more takes `new CanteenApiFactory(CanteenApiFactory.WholeDishShare)` (…) **and** lets another order take portions first: even at 100 % an order may not hold more than the dish's total, so *11 of 10* is `Order.TooManyPortions`, never `DailyMenu.SoldOut`."

**Re-run:** 423/423 integration tests.

### 21 · `postman-newman`: the collection's own line ends

**Before** (*Editing the file*): "`json.dump(c, f, indent=2, ensure_ascii=False)` plus a final newline, LF endings".

**Bad output it would have produced.** The working copy holds the collection with CRLF line ends: an LF dump rewrites every line, the whole-file reformat the skill's next sentence warns about. Checking first that a load and dump gives back the same bytes showed it before anything was written.

**After:**

> "`json.dumps(c, indent=2, ensure_ascii=False)` with CRLF line ends and a final CRLF, as the working copy holds it; the load-and-dump round-trips the file byte for byte, so check that first"

**Re-run:** `git diff --stat` shows only the changed requests.

### 22 · `angular-frontend`: add translations as text

**Before** (rule 17): nothing about how to edit the translation files.

**Bad output it would have produced.** Loading `messages.fr.json` and writing it back with `json.dumps` turns the one no-break space the file keeps as the escape `\u00a0` into the character itself: a changed line in a file where only four lines were added. A check that the load and dump give back the same bytes caught it before anything was written; `messages.ro.json` round-trips.

**After:**

> "**Add translations as text**, as new lines before the file's closing braces: `messages.fr.json` keeps one no-break space as the escape `\u00a0`, so loading and re-dumping it with `json.dumps` rewrites a line nobody changed (S1)."

**Re-run:** `git diff` of `messages.fr.json` shows only the four new lines; `npm run i18n:check` 739 of 739.

### 23 · `angular-frontend`: a CommonJS package one page needs

**Before** (rule 14): "A new npm dependency only with a reason in the PR; versions are pinned (…)", nothing about how to load it.

**Bad output it produced.** `const { create } = await import('qrcode')` passed every spec (Vitest loads the CommonJS module with its names) and drew no QR code in the browser, where the bundler hands the exports over as `default`: `t is not a function`, caught and shown as an empty box.

**After:**

> "A package only one page needs is imported with `await import('<pkg>')` inside a token's factory, so it is a lazy chunk; a CommonJS one goes in `angular.json`'s `allowedCommonJsDependencies` with its own CommonJS dependencies (the build names them), and its exports arrive as `default` from the app's bundler but as the module itself in Vitest: `const { create } = module.default ?? module`"

**Re-run:** the QR e2e test finds the code on the ticket on all three projects.

### 24 · `frontend-testing`: projected content exists while the dialog is closed

**Before** (*Dialogs*): how a spec opens and closes `cc-dialog`; nothing about its content's life.

**Bad output it produced.** The counter's scanner, projected into `cc-dialog`, was created with the page: the camera started on load, read the code and emitted before *Scan ticket* was pressed, and the dialog then opened on a scanner that had stopped. The specs' camera never resolved, so none of them saw it; the e2e run did.

**After:**

> "a counter (`cameraAsked`) proves the camera starts only when *Scan ticket* opens the dialog, since **projected content is created with the parent even while `cc-dialog` is closed**" (and in `angular-frontend`'s *Context*: such a child goes inside the page's own `@if (open)`)

**Re-run:** the counter page's specs (59) and the QR e2e test, green.

### 25 · `angular-frontend`: an accessible name starts with the words in view

**Before** (rule 17, *Languages*): "an accessible name that holds a dish, a day or a time is a function in a `LABELS` object per file"; nothing about its words.

**Bad output it produced.** A button reading *Reset password* was named *Reset the password of Ana*, *Make manager* was *Make Ana manager*, *Copy to…* was *Copy the menu of Wed 4 Nov to another day*, and the two *Make…* names in French the same way: someone who speaks to their computer says the words they see, and no such button exists (WCAG 2.5.3). The counter's *Undo* kept its name while it read *Saving*. axe's `label-content-name-mismatch` found them once it ran.

**After:**

> "**An accessible name starts with the words in view** (2.5.3): an `aria-label` that adds whose button it is puts the visible text first (*Reset password for Ana*), in every language; a button that reads *Saving* for a moment drops its `aria-label` for that moment"

**Re-run:** the names reworded in en, ro and fr with their specs and three e2e locators; `accessibility.e2e.ts` and the 36 state scans, green.

### 26 · `angular-frontend`: a bare `href="#…"` under `<base href="/">`

**Before** (*Context*): "`index.html` needs `<base href="/">` or a two-level URL loads a blank page"; README §8.5 said "a skip link leads to the content".

**Bad output it produced.** Both shells had `<a href="#content">`. With the base it is `/#content`: on `/week`, `/orders` or `/manage/dishes` *Skip to content* loaded the home page instead (WCAG 2.4.1). No spec pressed it and axe cannot tell. The end-to-end test written first (Tab, Enter on `/week`) failed with the page on `/`.

**After:**

> "**Never a bare `href="#…"`:** with `<base href="/">` it is `/#…` and leaves the page (the skip link did, on every page but the menu). Move the focus in script (`focusContent`, `focusWhenRendered`)."

**Re-run:** `cc-skip-link` with its spec; `navigation.e2e.ts`'s skip-link test, green on the desktop and the phone.

### 27 · `angular-frontend`: the focus after a control is replaced, and room for its ring

**Before** (rule 13): "a 2 px focus ring in the text colour on every control; touch targets at least 44 px"; nothing about where the focus goes or what cuts the ring.

**Bad output it produced.** Pressing *Delete* swapped the button for *Delete for good?* and *Keep* and the focus fell to the page; the same after the counter's *Mark picked up*, the cart's last *One less*, a dish's *Edit* and a form's next step. And the ring was cut where a frame scrolls or clips: *Show as* (`overflow-hidden` for its corners), the menu's days, the pickup windows, a scrolled table's last column. My first fix for the days, padding and `scroll-padding`, did not hold: the browser left the last day 1 px from the edge.

**After:**

> "**The focus is never left on nothing.** A control that is replaced when pressed (…) moves the focus to what replaced it with `focusWhenRendered`; after an answer from the API, with `{ ifLost: true }` (…). A delete's second click puts the focus on *Keep*, never on the delete." and "**Room for the focus ring** (2 px, 2 px away): a row or column of controls that scrolls gets padding on every side and `ccFocusRoom` (`scroll-padding` does not do it …), and a frame that holds controls does not use `overflow-hidden` to round its corners."

**Re-run:** specs of each swap (`document.activeElement`) and of `ccFocusRoom` and the table frame; the keyboard walks of every area at 360 and 1280 px report every stop's ring whole.

### 28 · `efcore-sqlite-repositories`: a nested projection's subquery on SQLite

**Before** (*Read interfaces*): "Every read is `AsNoTracking()` and `Select`s straight into the interface's records"; nothing about what a subquery inside a nested collection may refer to.

**Bad output it produced.** `EfStudentOrdersReader` read each line's rating with `context.DishRatings.Where(rating => rating.OrderId == order.Id && …)` inside `order.Lines.Select(...)`. SQLite cannot run the SQL `APPLY` this needs, so `GET /api/v1/me/orders` answered 500 for every student, even one with no orders. It built and passed the unit tests; five integration tests failed.

**After:**

> "**A subquery inside a nested projection refers only to the row it is in** (the line, through its own key, `EF.Property<Guid>(line, "OrderId")`), never to the outer row (`order.Id`): that needs SQL `APPLY`, which SQLite does not have …"

**Re-run:** `GetMyOrdersEndpointTests`, 7 of 7, then the whole suite.

### 29 · `frontend-testing`: `--include` compiles only the specs it names

**Before** (*Context*): "Measure one frontend area with `npx ng test --watch=false --coverage --include "<glob>"`"; nothing about what it leaves out.

**Bad output it produced.** RT2 added `liked` to `StudentOrder`'s lines. `ng test --include` over the changed areas passed 346 specs, while seven specs elsewhere (the cart store, the ticket, the menu page) built order lines without `liked` and no longer compiled. Only the full `npm test` showed it.

**After:**

> "**`--include` compiles only the specs it names:** `npx ng test --include <glob>` passed a model change that left seven other specs not compiling (…); only the full `npm test` builds every spec, so run it before calling a change done."

**Re-run:** `npm test`, 1373 of 1373 in 74 files.

### 30 · `efcore-sqlite-repositories`: a child list the domain keeps in order

**Before** (*Repository and unit-of-work contract*): "Reads used by commands (`GetByIdAsync`, `GetByDateAsync`) are **tracked** and `Include` the children."

**Bad output it produced.** `EfWalletRepository.GetByStudentIdAsync` used `Include(wallet => wallet.Entries)`. `Wallet.Entries` says "oldest first", but SQLite returns child rows in no fixed order, and `EfWalletRepositoryTests` read a charge before the top-up it followed, once in a full run.

**After:**

> "**When the domain promises an order for a child list** ("oldest first", a ledger), the `Include` orders it (`Include(w => w.Entries.OrderBy(e => e.CreatedAtUtc).ThenBy(e => e.Id))`) …"

**Re-run:** the wallet's integration tests three times in a row, then the whole suite, 1798 of 1798.

### 31 · `angular-frontend`: a hint never blocks on what was not read

**Before** (rule 1): "A hint (disabled *Add to cart*, *closed* label, *full* slot) is computed only from data the API returned"; nothing about a hint whose data is missing.

**Bad output it produced.** The ticket's first `payBlocked` was "the wallet pays and the balance is short *or unknown*". When `GET /me/wallet` failed, a student changing a wallet order could not save, even to take a dish off and get money back.

**After:**

> "**A hint never blocks on what was not read:** with the data missing (a balance that failed to load) the button stays enabled and the API decides …"

**Re-run:** `cart-panel.component.spec.ts`: *Save changes* with no balance read, and with a change that costs less on an empty wallet.

### 32 · `angular-frontend`: the column people came for, on a phone

**Before** (rule 13): "a list of records is a semantic `<table>` … at every width, scrolling sideways in its frame with `stickyFirst` on a phone"; nothing about what must be in view before scrolling.

**Bad output it produced.** The wallet's history had *When*, *What* and *Amount*, with *When* sticky: at 360 px the two first columns filled the frame and no amount showed. Every spec and the axe scan passed.

**After:**

> "**On a phone, the column people open the page for is in view without scrolling:** a secondary value (the time, an order's link) goes on a second line of the first cell instead of taking a column …"

**Re-run:** the same shots in Romanian and French at 360 px: each amount in view.

### 33 · `cqrs`: a route that reads the body itself

**Before** (rule 7): nothing about a request whose exact text matters, or about how much of a body an open route reads.

**Bad output it produced.** The webhook's first version took its size limit from `RequestSizeLimitAttribute`, and a larger body answered 413 without a `code`. No test could see it: the integration tests' server does not enforce the limit.

**After:**

> "**A route that reads the body itself** (a webhook, whose signature covers every byte) binds it in the request's static `BindAsync(HttpContext)` … and, being open to anyone, sets `.WithMetadata(new RequestSizeLimitAttribute(bytes))`; over it is 413 `Request.TooLarge`. Kestrel enforces that, the integration tests' server does not: try it once with `curl`."

**Re-run:** `RequestErrorsTests` for the code, and 300 KB posted to the running API: 413.

### 34 · `cqrs`: a body on a `DELETE`

**Before** (rule 7): nothing about the method of a route with a body; every body so far was on a `POST` or a `PUT`, where minimal APIs infer it.

**Bad output it produced.** `DeleteMyAccount`'s endpoint took `DeleteMyAccountRequest request` as `ChangePassword`'s does. The API refused to start ("Body was inferred but the method does not allow inferred body parameters"), so every integration test failed, not only the route's.

**After:**

> "**A `DELETE` (or `GET`) with a body** names it `[FromBody]`: minimal APIs never infer a body for those methods and refuse to start (…, P1's `DeleteMyAccount`)."

**Re-run:** the route's 7 integration tests and the route matrix green; Newman's `DELETE` requests with a raw body green twice.
