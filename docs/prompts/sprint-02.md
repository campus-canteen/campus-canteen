# Skill log, Sprint 2

*[The skill log](README.md) · entries 1 to 7 · the template for a new entry is in the [index](README.md)*

## 1 · 2026-10-28 · The five skills written (no skill run)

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

## 2 · 2026-10-28 · `cqrs`: all 11 slices to commands and queries, Sprint 1 feedback fixed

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
- **Skill change:** yes, three rules (see [before → after 1](skill-improvements.md#1--cqrs-check-cross-aggregate-rules-before-changing-the-aggregate)):
  1. the order of steps in a command handler (a real bug, reproduced);
  2. the endpoint-mapping convention (`ToCommand()` / `ToQuery()` on the request);
  3. one shared helper for a rule used by two handlers, which keeps `Guid.Empty` errors in the domain.

## 3 · 2026-10-28 · `efcore-sqlite-repositories`: EF Core + SQLite behind the same interfaces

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
- **Skill change:** yes, the child relationships must be required (see [before → after 2](skill-improvements.md#2--efcore-sqlite-repositories-child-relationships-must-be-required)).

## 4 · 2026-10-28 · `unit-testing`: domain and handlers, 100% covered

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
  - the coverage filter silently dropped every handler (see [before → after 3](skill-improvements.md#3--unit-testing-the-coverage-filter-must-not-drop-the-handlers));
  - the skill left no honest way to reach 100% on code a unit test cannot reach (see [before → after 4](skill-improvements.md#4--unit-testing-unreachable-code-test-the-guard-exclude-only-ef-only-constructors)).

## 5 · 2026-10-28 · `integration-testing`: real HTTP on in-memory SQLite, all 11 slices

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

## 6 · 2026-10-28 · `code-review`: the whole repository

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
  - The table is in [`REVIEW.md`](../../REVIEW.md).
- **Skill change:** none. The output matched the format on the first run.

## 7 · 2026-10-28 · Review findings fixed through the skills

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
