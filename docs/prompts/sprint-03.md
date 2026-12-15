# Skill log, Sprint 3

*[The skill log](README.md) · entries 8 to 12 · the template for a new entry is in the [index](README.md)*

## 8 · 2026-11-04 · All five skills: a Context section each, Sprint 3 scope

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

## 9 · 2026-11-04 · `postman-newman`: new skill, and the collection brought up to it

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

## 10 · 2026-11-05 · `GetMyOrders`: the first query over a read interface

- **Asked:** "We can start now on the suggested things, like slices and rules." (`GetMyOrders`, README §7 row 16, UC-08.)
- **Skills:** `cqrs` → `efcore-sqlite-repositories` → `unit-testing` → `integration-testing` → `postman-newman`, in that order.
- **Result:** `IStudentOrdersReader` in the domain, `EfStudentOrdersReader` (one `AsNoTracking` projection, filter, order and page in SQLite), the slice under `Features/Orders/GetMyOrders/` on `/api/v1/students/{studentId}/orders`, 7 handler tests, 6 integration tests, 6 Postman requests. 299 tests, coverage 100%, Newman 289/289 twice. Paging and sorting recorded as D27.
- **What held up:** the read-interface rules added in entry 8 were enough on the first try: no `DbContext` in the handler, a fake reader for the handler tests, a projection straight into records, an empty page instead of a 404.
- **Lesson for later runs:** a paging test needs more rows than one page, and with a page of 20 that means 21 orders. `CanteenApiFactory` now takes app settings (`new CanteenApiFactory(("Canteen:OrdersPageSize", "2"))`), and the `integration-testing` *Context* says so. Use it whenever a test needs a smaller limit than production.

## 11 · 2026-11-05 · `GetDailyReport`: the kitchen's day, counted like the forecast

- **Asked:** "Start GetDailyReport." (UC-09, README §7 row 17.)
- **Skills:** `cqrs` → `efcore-sqlite-repositories` → `unit-testing` → `integration-testing` → `postman-newman`.
- **Result:** `IDailyReportReader` in the domain; `EfDailyReportReader` with two read-only projections (the menu's stock and slots, the demand summed per dish and status in SQLite); the D6 rule as one query, `Persistence/Queries/DemandQueries.CountedLines`, for the forecast to reuse; a new `Reports` resource with `GET /api/v1/reports/daily?date=`. 3 handler tests, 5 integration tests (every order status on one day, a menu without orders, 404, two 400s), a self-contained `Reports` Postman folder. 307 tests, coverage 100%, Newman 308/308 twice. Recorded as D28.
- **Note for later runs:** a projection that is queried further (here `Where` and `GroupBy` on the counted lines) is built as a member-init type, a class with `init` properties, because EF Core composes queries over member-init and anonymous types but not over values made by a constructor. This was chosen up front, not learned from a failure; the `efcore-sqlite-repositories` skill now states it.

## 12 · 2026-11-05 · The hard rule, proven: and a 500 the proof found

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
