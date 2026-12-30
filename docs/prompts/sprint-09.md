# Skill log, Sprint 9

*[The skill log](README.md) · entries from 127 · the template for a new entry is in the [index](README.md)*

## 127 · 2026-12-20 · The waste in the reports (Sprint 9 item 2)

- **Asked:** "read the overall project to see how item 2 can be implemented. make a plan for it. we will then create a new branch, implement it, and make sure all tests run" (M5), then "go, portions only for leftovers": the leftover and the no-shows, and what the no-shows cost, in the day and period reports, the period's CSV and *Today*. No new route, rule, table or migration.
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`, `angular-frontend`, `frontend-testing`.
- **Result:** routes 17 and 30 give `leftover` (cooked that no order took, never below 0), `wasted` (with the no-shows' portions) and `noShowValue` (the no-shows' lines at their ordering-time prices, R32) per dish, per day and in the totals, and the period's totals `wasteRate`; the leftover is counted in portions only, since it has no price of its own (M5's choice: the dish's current price would change past reports). `ReportQueries.Demand` sums each group's `UnitPrice * Quantity` in SQL, so no round trip was added; `Shared/Waste` holds the two formulas both responses use. The period report shows *Wasted* of cooked, the rate in a sentence and three more columns in both tables and exports; *Today* shows *Waste* once the API's clock is past the last pickup window, with a note before. 1413 unit tests and 960 integration tests, coverage 100 %; Newman 596 requests and 1347 assertions, twice on one database; 1745 specs; 996 texts in Romanian and French.
- **Bad output, and where it came from:** (1) A no-break space written as the character in a `$localize` failed `npm run lint` (`no-irregular-whitespace`); the file's other message wrote the escape, which no rule said. (2) The first totals record of route 30 mixed positional parameters with `init` properties for the new fields, unlike every other response; made positional before any test ran. (3) The Postman empty period compares the whole totals object with `eql`, so an added field fails it even though the request did not change; found by reading the folder before the run.
- **Skill change:** `angular-frontend` rule 17 (a no-break space in TypeScript is the escape `\u00a0`; the translation files keep the character) and the *Context* of all seven skills (`Shared/Waste`, `Demand`'s `Value`, `WasteTests`, `ReportWasteEndpointTests` and 960 integration tests, the Reports folder's waste checks and 1347 assertions, the period report's and Today's waste, `MANAGE_WORDS`, 1745 specs).

## 128 · 2026-12-20 · Order again from My orders (Sprint 9 item 1, first part)

- **Asked:** "let's take item 1", then, since favourites need M1's migration and new numbers, *Order again* first on routes that exist (M5: "sure, go for it"). No new route, rule, use case, table or migration: the plan's "a query over the student's past orders" is the existing `GetMyOrders`, and the cart is saved through the existing `SaveCart` (route 36), whose R28 and R29 still decide. Favourites are the item's second part.
- **Skills:** `angular-frontend`, `frontend-testing`.
- **Result:** My orders has *Order again* on every order that can no longer change; it opens `/?again=<id>`. The menu page picks the cart's day or the first open day without a placed order (`chooseAgainDate`), waits for that day's saved cart and puts the order's dishes on it through `CartStore.orderAgain` (the larger quantity, capped by the portions left and one order's share; a dish off the menu or sold out left out), then says in whole sentences for which day and what was left out or cut down. 24 more specs (1769), a new end-to-end flow (`order-again`, desktop and phone; 41 tests, 83 runs), 1003 texts in Romanian and French.
- **Bad output, and where it came from:** the store first signalled the day's cart as loaded before applying it, so `orderAgain` filled the cart, the store counted that as the student's change, and the saved cart's answer was then ignored: a dish already saved for the day was lost. The first spec of the store (a saved dish and the order's together) caught it; the signal now comes after the saved cart is applied. The review before the PR found a second, smaller one: a dish sold out since but already on the saved ticket was named as left out while it stayed on it; it now counts as kept, and fewer when the order had more.
- **Skill change:** `angular-frontend` rule 10 (an action that waits for a store's load waits on a signal set after the load is applied) and the *Context* of `angular-frontend` (`orderAgain`, `chooseAgainDate`, *Order again* and `?again=`) and `frontend-testing` (1769 specs, the `order-again` flow, 41 tests and 83 runs).

## 129 · 2026-12-20 · Today's page covered whole, and the fake timers restored first

- **Asked:** "lets do 3": a small `test/` PR for the older uncovered branches of `today-page.component.ts` (84 % of its branches).
- **Skills:** `frontend-testing` (and `angular-frontend` read for the page).
- **Result:** the 9 branches left were all the page's fallbacks before any answer (`?? []`, `?? 0`, no window now before the clock), which the template reads only once a report shows, so no person can reach them. One spec reads the page's figures before anything answers (every list empty, no window now, the split all zero), so a chart or table moved outside that block later still draws an empty state. The page is now 100 % (statements, branches, functions, lines); 1770 specs, 98.94 % and 94.79 % in all. No production code changed.
- **Bad output, and where it came from:** the new spec's first run left the clock store's settings request open (a root store's request is not cancelled by the page's `destroy()`), and the file's `afterEach` called `http.verify()` before `vi.useRealTimers()`, so its throw left the fake timers on and the other 40 specs of the file failed with *Cannot configure the test module*. The spec now answers its requests; Today's `afterEach`, and the counter page's and the wallet's return, which had the same order, restore the real timers first.
- **Skill change:** `frontend-testing` *Context*: the timers-first rule is for every spec that fakes a timer, not only the cart's, and a root store's request is answered, not left to `destroy()`; 1770 specs.

## 130 · 2026-12-20 · Item 3's evidence: Evaluate over 20 weeks (run 2)

- **Asked:** "let's do the item 3 evidence", then "open the docs PR with run 2". Only the evidence: the third seasonal model, the backtest chart and the served model wait for D73, which is M1's.
- **Skill:** `ml-forecasting` (the existing Seed and Evaluate tools; no code changed).
- **Result:** two SYNTHETIC databases of 26 weeks (seed 42; seed 99 with the exam dip in weeks 22 and 23) in a temporary folder, each backtested over the last 20 weeks with 20 SSA variants (windows 5, 7, 10, 14; automatic rank and ranks 1 to 4; series 60). The baseline wins on both: 24.7 against the best SSA's 36.7 (seed 42), 28.2 against 30.2 (seed 99). Its errors are in the weeks after a change of level (an exam dip starting or ending), where SSA is as far off. README §10.6 has run 2, the tables, a suggestion for D73 and the commands to reproduce it.
- **Bad output:** none from the tools. The first summary given to M5 called the default SSA's 187.2 in seed 99's last week "SSA"; the best variant was 13.2 there, so the README names the variant for each number.
- **Skill change:** `ml-forecasting` rule 17 records run 2 beside run 1.

## 131 · 2026-12-20 · A review pass on `main`, and its one finding fixed

- **Asked:** "let's do the review pass on main" (a review table on request, not the sprint-end entry, which is M1's), then "yeah fix it and open the PR".
- **Skills:** `code-review` over the 42 code files changed since the Sprint 8 close (#204): the waste (#208), *Order again* (#212) and #213's specs; then `angular-frontend` and `frontend-testing` for the fix.
- **Result:** one Minor finding (error handling): with `?again=`, a failed load answered with no orders, so the menu page said *This order could not be found* under the load's banner. Fixing it found the same flaw in the older `?change=` path, where the failed load's banner was replaced by *This order can no longer be changed*. `fetch` now marks a failed load (`failed`), and `show` looks up no order after one. Two specs, each failing without the fix; 1772 specs.
- **Bad output, and where it came from:** the review was scoped to Sprint 9's changes, so it saw the `?again=` case and not the `?change=` one it copied; the fix's own reading found the second.
- **Skill change:** none; `frontend-testing` *Context* has the new count.

## 132 · 2026-12-20 · Favourites: star a dish, see it first and in Me (item 1, second part, R43)

- **Asked:** "so for the favourites issue, we will be doing everything migration included, i talked with m1 and its fine. so lets do 1"; then the choices: M5 runs the migration in their own terminal (Claude never runs `dotnet ef`), and the star on the menu with a list in Me. M1's go, as M5 relayed it, covers R43, routes 61 to 63 and UC-43. (M1, 21 Dec: M1 had not agreed to the migration beforehand; see entry 137.)
- **Skills:** `cqrs` (the domain `FavouriteDish` and the three slices), `efcore-sqlite-repositories` (the `FavouriteDishes` table and `EfFavouriteDishRepository`; the migration `AddFavourites` was made by M5, then read here), `unit-testing`, `integration-testing`, `postman-newman` (the fifteenth folder, `Favourites`), `angular-frontend` and `frontend-testing` (the star, the order, Me's section, the specs and an e2e flow).
- **Result:** 2433 .NET tests (+60), domain and handlers at 100 % (4093/4093 lines, 1357/1357 branches, 61 handlers); Newman 621 requests and 1383 assertions, twice on one fresh database; 1801 specs; the e2e suite with the new flow on desktop and phone (42 tests, 85 runs, 2 skipped).
- **Bad output, and where it came from:**
  - The first empty state in Me was three pieces of a sentence around a link to the menu; `npm run i18n:check` refused it (rule 17: a sentence is one message). It is one sentence now, without the link.
  - A dish card now holds two buttons, so the e2e flows that took a card's unnamed `getByRole('button')` would have pressed the star. They take `[data-add]` now.
  - The review of the whole change found two more. `UnstarDish` was not retried: a double tap's second delete finds no row, a `Concurrency.Conflict`, though R43 says unstarring never fails; it is retried once now, as `StarDish`. Me's *Remove* turned `disabled` while it waited, so a refused removal left the focus on nothing (rule 12); it is `aria-disabled` now.
  - Ordering the menu by the live stars would move a card away from the finger that starred it, and the focus with it. The page orders by the stars read when the day opened (`pinned`) and only the button's state follows the press.
- **Skill change:** `frontend-testing` *Context*: a card's add button is `[data-add]` in e2e. The *Context* of `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman` and `angular-frontend` names what exists now.

## 133 · 2026-12-20 · Sessions and Sign out everywhere (item 5, first part, R44, D78)

- **Asked:** "i have asked m1 about item 5, we can do it migration included, lets go for it"; then the choices: two PRs (sessions first, the audit log second), *Sign out everywhere* ends this session too and every other session gets its own *Sign out*, a decision D78 that amends D42, and the plan's list of staff actions for the audit log. M5 runs the migration `AddSessions` in their own terminal (Claude never runs `dotnet ef`). M1's go, as M5 relayed it, covers R44, routes 64 to 66 and UC-44. (M1, 21 Dec: M1 had not agreed to the migration beforehand; see entry 137.)
- **Skills:** `cqrs` (`AccountSession`, the three slices, `SignOut` as a handler, the session stored by `SignIn` and removed by the password, staff and student handlers, `SessionCheck`), `efcore-sqlite-repositories` (the `AccountSessions` table and `EfAccountSessionRepository`; the migration made by M5, then read here), `unit-testing`, `integration-testing`, `postman-newman` (the sixteenth folder, `Sessions`), `angular-frontend` and `frontend-testing` (`cc-sessions` in Me and the staff profile, the sign-in page's `?reason=everywhere`, specs and an e2e flow).
- **Result:** 2522 .NET tests (+89: 56 unit, 33 integration), domain and handlers at 100 % (4193/4193 lines, 1383/1383 branches, 65 handlers); Newman 643 requests and 1421 assertions, twice on one fresh database, and the `Sessions` folder alone; 1819 specs; the e2e suite with the new flow on desktop and phone (43 tests, 87 runs, 2 skipped).
- **Bad output, and where it came from:**
  - The sign-in handler was first drafted with a parameter object that does not exist; the handlers take their dependencies one by one, as `PlaceOrder`'s do.
  - The device was first worded *Edge on Windows*, English inside a value the API stores and every language shows; it is *Edge · Windows* now, the same in the three.
  - The current session's label used `bg-action-soft`, which the design does not have (only the state colours have `-soft`, D43); a status label is `bg-sunken` (`angular-frontend` rule 13 already says so).
  - The first full e2e run failed six older flows: `signOut` in `e2e/support/auth.ts` (and one staff sign-out in `passwords.e2e.ts`) looked for the button named *Sign out* without `exact`, and Me's new *Sign out everywhere* matched too. Both match exactly now.
  - An integration test expected a session seen after one hour to outlive 14 more days; the cookie's own sliding expiration (D42) renews it only after half its 14 days, so the test now has a request on day 8 and one on day 21.
  - Two compile errors from a missing `using` (`CampusCanteen.Domain.Accounts` in the data export, `Microsoft.AspNetCore.Mvc.Testing` in the endpoint tests).
- **Skill change:** `frontend-testing` rule 14: a name that begins another control's name is matched with `exact: true`. The *Context* of `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`, `angular-frontend` and `frontend-testing` names what exists now.

## 134 · 2026-12-20 · The audit log (item 5, second part, R45, D78)

- **Asked:** "lets go for 5b, the audit log"; then the choices: a student named in an entry by id, their email read live (none once the account is deleted); a change keeps its old and new values (a price, a role, an active state); kept forever and read at `/admin/audit`. M1's go, as M5 relayed it, covers R45, routes 67 and 68, UC-45 and the migration, which M5 ran in their own terminal (`AddAuditLog`; Claude only read it); D78 grows to cover the log. (M1, 21 Dec: M1 had not agreed to the migration beforehand; see entry 137.)
- **Skills:** `cqrs` (the `AuditEntry` aggregate, `GetAuditLog` and `ExportAuditLog` with their shared period check, `AuditTrail`, the ten commands that carry `ByAccountId` and the twelve handlers that record), `efcore-sqlite-repositories` (the `AuditEntries` table with no foreign key, `EfAuditLogRepository`, `EfAuditLogReader`), `unit-testing`, `integration-testing`, `postman-newman` (the seventeenth folder, `Audit`), `angular-frontend` and `frontend-testing` (the audit page, its sentences in three languages, specs and an e2e flow).
- **Result:** 2648 .NET tests (+126: 89 unit, 37 integration), domain and handlers at 100 % (4371/4371 lines, 1431/1431 branches, 67 handlers); Newman 667 requests and 1472 assertions, twice on one fresh database, and the `Audit` folder alone; 1870 specs; the e2e suite with the new flow on desktop and phone (44 tests, 89 runs, 2 skipped).
- **Bad output, and where it came from:**
  - Two integration tests expected `Audit.InvalidPeriod` for 2026-01-01 to 2027-01-01, which is 366 days counting both and allowed; the too-long case is now 2027-01-02.
  - `DeleteMenuItem` now reads the dish before deleting it (for the entry's label), so the fake's own not-found on delete could no longer happen and the handler fell to 91.3 % of its lines; `FakeMenuItemRepository.NextDeleteError` stands for the dish deleted in between, and a test proves nothing is recorded then.
  - A response factory named `From` clashed with the period's `From` property; it is `FromPage`.
  - Analyzer errors on the first build of the tests: CA2026 (`JsonDocument.Parse(...).RootElement` in a raw-JSON test, now `JsonElement.Parse`, as `integration-testing` rule 9 already says) and CA1859 (`StoredAsync`, a private helper declared `Task` though it returned a count, now `Task<int>`); fixed, none suppressed.
  - The Postman check of the log's order compared `atUtc` as text; it compares `Date.parse` now, since a fraction of a second makes text order wrong.
  - Scripted edits put bare LF lines into CRLF files (`app.routes.ts`, `areas.ts`, `api-error.ts`, two skills); each file was normalised to its own line ends.
  - The new e2e flow failed on both projects: `getByLabel('To')` also matched the staff rail's `nav` named *Administrator*, which contains "to". The date fields are found with `exact: true` now, and that test passes on desktop and phone; the rest of the suite had passed.
  - The page first numbered its reads so an older answer could not overwrite a newer one, but *Show* ignores presses while a read runs and *Newer* / *Older* are disabled meanwhile, so no two reads overlap; the numbering and its test were removed.
- **Skill change:** `frontend-testing` rule 14: a name that is part of another element's name, a label's too, is matched with `exact: true`. `unit-testing` rule 4: a write that can fail after a read of the same row gets a `Next<Write>Error` hook in its fake. `integration-testing` rule 6: a period counts both its days, so the too-long case is one day past the limit and the limit has its own passing case. The *Context* of `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`, `angular-frontend` and `frontend-testing` names what exists now.

## 135 · 2026-12-20 · A forecast chosen on evidence (item 3, D73)

- **Asked:** "i have m1's approval for anything, so keep that in mind", then "yeah go for item 3": Evaluate compares SSA, the baseline and a third seasonal model; the served model changes only if another wins; a backtest chart on *Forecast*; D73 recorded first. (M1, 21 Dec: M1 had not given that approval, for D73 or anything else; see entry 137.)
- **Skills:** `ml-forecasting` (`SeasonalMedianForecaster`, `BacktestComparison`, Evaluate's `--median-weeks`, run 3), `cqrs` (`GetForecastBacktest`, route 69, `BacktestCandidates`), `unit-testing` and `integration-testing` (the forecaster, the comparison, the handler, the endpoint and its matrix row), `postman-newman` (the `GetForecastBacktest` folder), `angular-frontend` and `frontend-testing` (`cc-forecast-backtest` on the Forecast page, the specs, the publisher flow's check).
- **Result:** run 3 (SYNTHETIC, seeds 42 and 99, 20 weeks): the median of five weeks 23.1 and 32.1 against the baseline's 24.7 and 28.2, SSA as in run 2, so the baseline stays served (D73: a candidate must win on both seeds). The route gave run 3's numbers on seed 42. 2684 .NET tests (+36: 25 unit, 11 integration), domain and handlers at 100 % (4458/4458 lines, 1445/1445 branches, 68 handlers); Newman 671 requests and 1484 assertions, twice on one fresh database, the `Forecast` folder alone on an empty and a 4-week seeded one; 1890 specs, lint, build and the translation check clean.
- **Bad output, and where it came from:**
  - CA1859 on `BacktestComparison`'s private `Week`, whose parameter was an `IReadOnlyList` of tuples; it takes the array it is given.
  - A scripted edit of `ForecastHandlers.cs` asserted a doc comment that was not there word for word; it stopped before writing, and was redone with the file's own text.
  - New `.cs` files were written with LF beside CRLF neighbours, and a scripted edit of `forecast-labels.ts` doubled every carriage return (it replaced `\n` with CRLF in text that already had CRLF). Each file was normalised to CRLF.
  - Two specs were wrong, not the component: a `cc-kpi`'s words hold its value twice (the figure and its `sr-only` text), and `csvLines` ends with an empty line after the last CRLF.
  - Running the `GetForecastBacktest` Postman subfolder alone failed eight assertions with 401: the sign-in is the `Forecast` folder's Setup, so a subfolder is never run alone (the skill already says *top-level* folder).
  - A background seed command reported exit 1 after both databases were seeded; the failing part was the command after them, not the seed.
- **Skill change:** `ml-forecasting` rule 9 and rule 17: D73's rule for being served (any candidate, 20 weeks, both seeds) and the `--median-weeks` flag; `frontend-testing` *Context*: `forecastBacktest()` and the two spec pitfalls above. The *Context* of `cqrs`, `unit-testing` (68 handlers), `integration-testing` (1075 tests, 303 matrix cases), `postman-newman` (572 items, 671 requests, 1484 assertions), `angular-frontend` and `frontend-testing` (1890 specs) updated.

## 136 · 2026-12-21 · The menu copy test's flake: a past day judged before the clock answered

- **Asked:** "yeah fix the flaky menu copy test", after the publisher flow's *a menu copied to a free day* failed on #224's run and on `main` (1 run in 3 or 4).
- **Skills:** `angular-frontend` (the Menus page), `frontend-testing` (the spec).
- **Result:** not the test's fault. `MenusPageComponent.loadPast` compared the typed day with `today()`, which is `''` until `GET /canteen/settings` answers, and `date >= ''` is always true, so a click that beat the answer showed *Menus from today on are in the list below* for a day 400 days back. *Show menu* now waits for `today()` and `loadPast` returns while it is empty; a new spec types a past day before the clock answers (it fails without the fix). 1891 specs, lint, build and the translation check clean; the publisher flow 6 of 6 in Edge, then the whole end-to-end run.
- **Bad output, and where it came from:** CP1's page, written with `angular-frontend`, whose rule 2 said what needs the clock waits for it but not that a comparison with the API's today is such a thing.
- **Skill change:** `angular-frontend` rule 2: **before** "anything that needs them stays disabled until it loads"; **after** the same, plus that a check against the API's today waits for it too, with this case. README §11: 1891 specs.

## 137 · 2026-12-21 · M5's work checked after the merge; the record of M1's agreement corrected

- **Asked:** M1: "start the review" of #212 to #226 (merged by M5 under D77, checked by nobody since), then "we will keep the migrations … he didn't first speak to me before he did them, so we will fix the documents, but keep his other work", and for D73: "I did not agree, but keep it like the migrations".
- **Skills:** `code-review` over `ea47e6c..db4f176`, item by item; no code generated.
- **Result:** CI's steps on `main` all green (2684 tests at 100 %, Newman 671 / 1484 twice, k6, 1891 specs, e2e 89 + 2 skipped and the late run in Edge); the review found nothing in the code. The three migrations apply to an existing `canteen.db` and match the model. Entries 132, 133 and 134 had recorded M1's agreement to them, and entry 135 M1's approval of D73, as M5 relayed it; M1 had not been asked for either. M1 and M5 agreed to keep both; those entries, the sprint file, ADR-073, ADR-078, §15's D73 and the `efcore-sqlite-repositories` *Context* now say so.
- **Bad output, and where it came from:** a teammate's word that M1 had agreed (once as "approval for anything") was written into the docs as M1's agreement, and a decision and three migrations followed; no skill says that only M1's own message counts for D23 or for a decision.
- **Skill change:** `code-review` *Context*: the domain's aggregates now include `Wallets`, `Notifications`, `Waitlists`, `Favourites` and `Audit` (it stopped at `Ratings`).

## 138 · 2026-12-21 · The comparison on *Forecast* uses the median of five weeks

- **Asked:** M1, after the review of item 3 (entry 137) found that route 69 and the Forecast page compare `seasonal-median-3`, the weakest median of run 3: "fix the median".
- **Skills:** `ml-forecasting` (the default, Evaluate's, the docs), `unit-testing` and `integration-testing` (the names in five tests); a one-constant change made directly (D26).
- **Result:** `SeasonalMedianForecaster.DefaultWeeks` is 5, so `BacktestCandidates` (route 69, the Forecast page) and Evaluate's default use run 3's best median. Seed 42 seeded again on 21 Dec held the same 128 working days and gave run 3's numbers to the decimal; §10.10's example now shows the median of five weeks (23.1 overall, 56.4 in the week of 14 Dec, both from that run). ADR-073 says serving a median also needs a `Median` value for `Ai:Provider`. Nothing served changes.
- **Bad output, and where it came from:** entry 135's code kept the default it was written with (3) after its own run showed 5 was the better median; `ml-forecasting` said nothing about matching a candidate's default to the evidence.
- **Skill change:** `ml-forecasting` *Context*: the median's default is 5 (run 3's best), in the forecaster, `BacktestCandidates` and Evaluate.

## 139 · 2026-12-29 · A denser look on a desktop

- **Asked:** M1: "I want to work a bit on polishing the FE. right now, to many elements look 'mobile UI' like, with big rounded elements and no fine detail, lacking a 'mature' UI look", then, after before and after shots of 15 pages, "looks good. continue."
- **Skills:** `angular-frontend` (the variables, the base components, the pages), `frontend-testing` (the specs, the end-to-end run).
- **Result:** D80 (ADR-080), Sprint 9 item 9: two densities behind one set of CSS variables, finer corners and lines, the KPI strip, the pickup windows and ways to pay as framed lists, Me and the staff profile as panels of rows, a quieter staff rail without the language. 1891 specs, lint, build and the translation check clean; end to end 89 passed and 2 skipped in Edge (desktop, then phone and tablet, side by side on two APIs), the late run too; shots of the main pages at 1440 and 360 px, some in the dark theme, Romanian and French.
- **Bad output, and where it came from:** the pages kept the skill's sizes: rule 18 asked for 44 px at every width and pages wrote `h-11`, `w-11` and `text-4xl md:text-5xl` by hand, so a desktop got a phone's sizes and nothing could change them in one place.
- **Skill change:** `angular-frontend` *Context* (the sizes that follow the pointer, the radii, the button's `sm`, where the language switch is), rule 13 (**before** a box per tile and per choice; **after** one shared frame, `text-page` and `text-section`) and rule 18 (**before** 44 px both ways; **after** 44 px on touch through `min-h-tap` and `w-tap`, never `h-11` or `w-11`).

## 140 · 2026-12-30 · The card typed in the app, the wallet in one frame, the counter's notifications

- **Asked:** M1: finish refining the UI before item 4, and "integrate stripe directly in their UI … putting the credit card number and all. can we have this in our project as well?", then "yes" to item 10 in four PRs, starting with this one, with the Payment Element. After trying it: "add an option to mark notifications as read one by one and add notifications for when you get money in or out at the counter".
- **Skills:** `cqrs` (route 46's response, route 48), `unit-testing`, `integration-testing`, `postman-newman`, `angular-frontend`, `frontend-testing`.
- **Result:** D81 (ADR-081): route 46 answers with what Stripe's card fields need, `cc-card-top-up` opens a dialog with `cc-card-payment`, and `card-fields.ts` is the only file that knows Stripe.js. `CounterTopUp` and `CounterPayOut` join R39's kinds, no migration; *Mark as read* per row. 2696 backend tests, Newman 671 requests and 1482 assertions twice, the wallet's end-to-end flow on a desktop and a phone, 1918 specs, shots in the three languages and both themes. The real card fields were checked in Stripe's test mode: paid, refused in several ways, a bank's check passed and failed.
- **Bad output, and where it came from:** the dialog first said the card goes into Stripe's fields also with the fake provider, which has none; the shots showed it. A refused card was said twice, by Stripe's fields and by ours; only the real fields showed it.
- **Skill change:** *Context* only, in `cqrs`, `postman-newman` and `angular-frontend`.

## 141 · 2026-12-30 · A refined menu

- **Asked:** M1: "yes" to item 10b, the menu, from Claude's review of the shots: on a phone no dish showed without scrolling, the cutoff was said three times on a desktop, the category twice, and a group of one dish left a line empty.
- **Skills:** `angular-frontend`, `frontend-testing`.
- **Result:** `cc-menu-hero` is one slim strip, search and *Allergens* share a line at every width, the allergen note is a plain line, `cc-pan` has the price beside the name and no category, and small groups stand side by side. The ticket says the one-order rule and no longer repeats the cutoff beside the menu. No route, rule or API change. Shots at 1440, 800 and 360 px, in the three languages, two of them in the dark theme.
- **Bad output, and where it came from:** the pan had carried 12 px of empty space under its buttons since the star (R43): an empty live region was a child of a flex column, whose gap applies to it too. Only the shots show it.
- **Skill change:** `angular-frontend` *Context* (the band, the groups, the filter's name) and rule 13: an empty live region is never a direct child of a container with a gap.

## 142 · 2026-12-30 · Refined staff pages

- **Asked:** M1: "merge the PR and go on" to item 10c, from Claude's review of the shots: the add forms push the lists down, *Forecast* is four screens long, *Today* leaves holes, *Export CSV* takes a line of its own.
- **Skills:** `angular-frontend`, `frontend-testing`.
- **Result:** *Add a dish* and *Add a staff account* are dialogs (`cc-dialog` has `wide`), *Forecast* has *Plan* and *Accuracy* and asks for the accuracy only when shown, *Today* is two columns that fill on their own, *Export CSV* is on the heading line. No route, rule or API change. Shots at 1440, 1100 and 360 px, three languages, both themes.
- **Bad output, and where it came from:** *Export CSV* and *Show as* were first put in a wrapper together, and *Show as* collapsed and ran out of its panel: `styles.css` makes the choice's parent a size container, which a shrinking wrapper turns to nothing. Specs cannot see it (no layout in jsdom); the shots did.
- **Skill change:** `angular-frontend` *Context*: where *Export CSV* goes and why the choice stays the row's direct child; the dialogs and the two views.
