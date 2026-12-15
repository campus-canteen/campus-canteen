# Skill log, Sprint 4

*[The skill log](README.md) · entries 13 to 35 · the template for a new entry is in the [index](README.md)*

## 13 · 2026-11-10 · Sprint 3 review fixed: a token on `Order`, one base for the test hosts

- **Asked:** "Pull the changes locally and fix the BE problems flagged last time." (`REVIEW.md`, Sprint 3, findings 1 and 2.)
- **Skills:** `efcore-sqlite-repositories` (the token), `integration-testing` (the two-`DbContext` test and the factory base).
- **Result:** `Order` gets a `Guid` shadow `Version`, stamped in `StampVersions()` with entries and slots; `IOrderRepository.UpdateAsync`'s doc says what it now detects. New test: one order read by two scopes, one cancels, the other picks it up; the second save is `Concurrency.Conflict` and the order stays `Cancelled`. With the token line removed the test fails, so it proves the fix. `CanteenApiFactoryBase` now holds what both hosts repeated. The empty `Features/Canteen/CanteenEndpoints.cs` (added by #45, mapped nowhere) is deleted. 351 tests, coverage 100% (876/876, 304/304), Newman 308/308 twice on a fresh database.
- **Skill change:**
  - `efcore-sqlite-repositories`, mapping rule 7: the token was listed as "on `DailyMenuEntry` and `PickupSlot`", so the `Order` mapping got none and nothing asked whether it needed one. The rule now gives the reason a token exists (counters a race can overshoot, **and** aggregates with a status state machine), names `Order`, and asks the question for every new aggregate. Before/after 6.
  - `integration-testing`: the *Context* and host sections describe `CanteenApiFactoryBase`, and a new factory derives from it instead of repeating it; the test count and the list of concurrency tests are updated.

## 14 · 2026-11-10 · `GetCanteenSettings` and pickup slots in time order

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

## 15 · 2026-11-10 · `angular-frontend`: new skill, and the UI moved onto the API's clock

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

## 16 · 2026-11-10 · `frontend-testing`: new skill, 67 specs and 3 end-to-end tests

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

## 17 · 2026-11-10 · Angular 19 → 22, and a late-cutoff launch profile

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

## 18 · 2026-11-10 · Karma → Vitest, and Angular's current defaults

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

## 19 · 2026-11-10 · The frontend in CI, and short artifact lifetimes

- **Asked:** "Start wiring the FE in CI. Can we do something about artifacts? … the capacity will fill … delete the artifacts we have now and set some rules … to make the retention time smaller."
- **Skill:** `frontend-testing` (what CI runs, and how to read a failed run's report).
- **Result:**
  - A second CI job, *Frontend build, specs, end to end*: `npm ci`, build, Vitest specs, then Playwright with its own API on a fresh database.
  - The 17 old `coverage-report` artifacts are deleted, and the repository's artifact and log retention went from 90 to 14 days.
  - `coverage-report` is now kept 7 days. `playwright-report` is uploaded only on failure and kept 5 days (D34).
- **Skill change:** `frontend-testing` *Context* gains a **CI** bullet: what the job runs, and where a failed run's report and traces are.

## 20 · 2026-11-10 · `ml-forecasting`: new skill, written before the code; the Train tool dropped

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

## 21 · 2026-11-10 · Seed tool: SYNTHETIC history through the domain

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

## 22 · 2026-11-10 · `GetDemandForecast` in baseline mode, and its log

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

## 23 · 2026-11-11 · Docs and skills brought back in line with the code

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

## 24 · 2026-11-11 · The frontend CI job moved into the Playwright image

- **Asked:** "The action from the PR ran for about 10 minutes … and failed on installing playwright chromium", then "let's first fix the CI with option 3" (run the job in Microsoft's Playwright image).
- **Skill:** `frontend-testing` (its CI section).
- **Result:**
  - The log, not a guess, gave the cause: `npx playwright install --with-deps chromium` installs about ten packages from Ubuntu's mirrors, and the runners could not resolve them (`Temporary failure resolving 'archive.ubuntu.com'`). apt waited about 20 s per package, so the step failed after 11 minutes, twice; GitHub reported no incident, and the API job, which uses no apt, passed.
  - The job now runs in `mcr.microsoft.com/playwright:v1.64.1-resolute` and the install step is gone (D39, ADR-039). First run: image pulled in about 26 s, .NET, Node and the Europe/Bucharest zone fine inside it, 67 specs and 3 end-to-end tests green, the job in 2 minutes instead of 11.
- **Skill change:** `frontend-testing` *Context*: CI runs in the image and never adds `--with-deps` back; bumping `@playwright/test` bumps the image tag in the same PR.
- **Lesson for later runs:** a CI step that downloads from a third party fails PRs that never touched it. Prefer what the runner or a pinned image already holds, and read the failed step's log before re-running: one re-run 15 minutes later failed the same way.

## 25 · 2026-11-11 · Pickup settings from the API; a stale server that faked an end-to-end failure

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

## 26 · 2026-11-11 · End-to-end runs no longer leave databases behind

- **Asked:** "Where exactly is the data from the database stored?", then "add the e2e cleanup and delete the old files".
- **Skill:** `frontend-testing`.
- **Result:** looking for `canteen.db` found seven `campus-canteen-e2e-<timestamp>.db` files in the temp folder, one per `npm run e2e`: `playwright.config.ts` created a fresh database each run and nothing deleted it. The path is now chosen once into `E2E_DATABASE` (workers load the config again, and `Date.now()` would differ), and `e2e/global-teardown.ts` deletes it with its journal files after the run. Checked: 3/3 end to end, no new file left, no warning; the seven old files deleted.
- **Skill change:** `frontend-testing` *Context* and layout: the teardown, and that a setting which creates a file needs the same cleanup.
- **Lesson for later runs:** a test setup that creates something outside the repository (a temp file, a process) needs its teardown in the same change; nothing else will ever remove it.

## 27 · 2026-11-11 · Seed tool: a pickup window overflowed, so windows are sized from the plan

- **Asked:** "Run the seed tool so I can inspect the data."
- **Skill:** `ml-forecasting` (rule 16).
- **Result:** the first run stopped on 19 Aug 2026 with `PickupSlot.Full`, after saving every day before it. The same command had passed the day before.
  - **Cause:** every window got one capacity, `orders / 6 + 5`, while the four lunch-peak windows each drew `orders / 8` on average: about 3 standard deviations of room, so over 4 peak windows × 129 days a run overflowed one now and then. A day later the range moved by a day, the same seed drew other numbers, and one window overflowed.
  - **Fix:** each order's window is chosen while planning the day (`PlannedOrder`), and each window's capacity is its planned bookings × 1.2 + 5, as the stock is sized. A booking can no longer find its window full.
  - Re-run on a fresh `canteen.db`: 129 working days, 43,796 orders (1,273 cancelled), 186–500 portions a day; checked in SQLite: no slot over capacity (tightest 9 of 16), 12 slots per menu, no negative stock. A second run into another file gave the same numbers. README §10.3 updated.
- **Skill change:** `ml-forecasting` rule 16 says how windows are sized and why.
- **Lesson for later runs:** a generator that passes once can still fail on another day: size every limit from what was actually planned, never from an average, and the tool's "stop on the first refused step" rule (which caught this) stays.

## 28 · 2026-11-11 · The demand forecast in the publisher workspace

- **Asked:** "Let's also hook up the AI forecaster in the UI."
- **Skills:** `angular-frontend` → `frontend-testing`.
- **Result:** `ForecastApiService` (`GET /api/v1/menu/forecast?days=5`), `DemandForecast` / `ForecastDay` models mirroring the API's records, a message for `Forecast.NotEnoughHistory`, and `DemandForecastComponent` in the publisher workspace: the next working days with portions and likely range, which forecaster answered and the history it read, the menu date being built marked. Display only: it fills in nothing (R10). The publisher page loads it with its other data. 10 new specs (82), and the publisher end-to-end flow checks the panel (on a fresh database the API has no history, so it accepts the message or the table). Checked against the seeded database: the real response matches the model (baseline, 129 days, 397 to 488 portions).
- **Skill change:** *Context* only: the forecast service and component (`angular-frontend`); 82 specs, the `forecast()` builder, and that a page loading several things answers every request in each spec's setup (`frontend-testing`).

## 29 · 2026-11-11 · The SSA forecaster: ML.NET in the API

- **Asked:** "How much of the AI part do we actually have?", then "can we start to build it now? What remains will be left for Sprint 5."
- **Skills:** `ml-forecasting` → `cqrs` (the provider) → `unit-testing` → `integration-testing`.
- **Result:** `Microsoft.ML` and `Microsoft.ML.TimeSeries` 5.0.1 in `CampusCanteen.Forecasting`; `SsaDemandForecaster` (`ssa-w10`, mode `ml`): `ForecastBySsa` fitted on the current series in every call (D36), window 10, series 60, train size = the history, 95 % interval; `NotEnoughHistory` at 20 days or fewer before ML.NET runs (D35); `Forecast.ModelUnavailable` when the native code cannot load. `Ai:Provider = MlNet`; the committed value stays `Baseline` until the Evaluate tool decides (§10.6). Tests: 8 forecasting (real ML.NET: it follows a SYNTHETIC weekly shape within 15 portions, points inside intervals, deterministic; the guard and the load failure through a seam), 2 integration (22 working days through the API with `MlNet`: `ml`, `ssa-w10`, intervals, stock unchanged, log row; one week: baseline answers, log reason `Forecast.NotEnoughHistory`). 415 tests, coverage 100 % (1096/1096, 360/360).
- **Skill change** (before/after 9): rule 6 said one `MLContext` per instance, and the example kept it in a field and caught `InvalidOperationException`. The forecaster is a DI singleton, so that `MLContext` would be shared by concurrent requests, and catching `InvalidOperationException` would turn a real ML.NET bug into a silent fallback. Now: a new seeded `MLContext` per call, only native-load exceptions caught, the ML.NET call behind a delegate a test can replace (no coverage exclusion). Rule 9: the committed provider follows the evaluation. *Context* lists what exists.
- **Lesson for later runs:** check a skill's example against how the code is wired (a singleton here) before copying it.

## 30 · 2026-11-11 · SSA on Linux: the OpenMP runtime ML.NET does not ship

- **Asked:** after CI failed on Linux: "Go with option 3" (a container), then, after the check below, "go with the NuGet route".
- **Skill:** `ml-forecasting`.
- **Result:** the first CI run with real ML.NET tests (#62) failed four forecasting tests on the Ubuntu runner with `Forecast.ModelUnavailable` (the `MlNet` integration test fell back to the baseline as designed). Reading the ELF headers, not guessing, gave the cause: `libMklImports.so` needs `libiomp5.so` (Intel OpenMP), which ML.NET ships only for Windows, and its `RPATH` is `$ORIGIN`. A container was the chosen option, but no public image has the .NET 10 SDK and `libiomp5.so`, so it would have needed apt again or an image of our own; Intel's NuGet package `intelopenmp.devel.linux` has the file. `CampusCanteen.Forecasting` now copies it, with its licence, next to `libMklImports.so` in every output (D40, ADR-040, `THIRD-PARTY-NOTICES.md`; README §16 and risk 12 corrected).
- **Skill change:** *Context* (Spike A): Linux also needs `libiomp5.so`, where it comes from, never remove the copy, and how to diagnose a native load failure.
- **Lessons for later runs:**
  - A platform claim from a spike on one OS is not a result for another: Spike A ran on Windows only, and §16 said "Linux x64 is confirmed when the forecaster's tests first run in CI". They ran, and it was not.
  - A graceful fallback hides a broken dependency: the API answered, only the tests that asserted SSA itself noticed. Keep at least one test that fails when the model does not run.
  - Before building the option the user picked, check it can be built: here the container route had no image to use.

## 31 · 2026-11-11 · The Evaluate tool: SSA loses to the baseline, run 1

- **Asked:** "Commit and open the PR, then build the Evaluate tool."
- **Skill:** `ml-forecasting` (rule 17).
- **Result:** `tools/CampusCanteen.Evaluate` (`EvaluateOptions`, `Backtest`, `Report`): the API's own series (D6, D38) and forecasters, a rolling-origin backtest by calendar week, forecasts rounded as the API answers, MAE by week, overall and per weekday, a verdict, SYNTHETIC label. Read-only, about 3 s. **Run 1** on the seed-42 history: `ssa-w10` MAE **39.5** vs `seasonal-naive` **17.4** over 27 days; SSA worst on Monday (64.0) and Friday (82.2). The API keeps `Ai:Provider = Baseline`. README §10.4 (Spike A's "window 10 follows the pattern" does not hold on this data), §10.6 (run 1), §8.2, §12, §17, §18.
- **Skill change:** rule 17 says how the backtest groups weeks (calendar weeks, holiday or unfinished weeks shorter), rounds like the API and labels data; *Context* lists the tool.
- **Lesson for later runs:** a spike's parameters are a starting point, not a result: measure them on the data the API will serve before trusting them. Here the measurement contradicted Spike A within a day of the model existing.

## 32 · 2026-11-11 · `frontend-design`: Anthropic's skill installed, and a critique of our UI

- **Asked:** "Install the anthropic FE/UI skill and use it to check our FE."
- **Skill:** `frontend-design` (third-party, new). Read in full before installing: guidance only, no scripts; Apache 2.0. Installed in the project (M1's choice over user-level or the `example-skills` plugin), copied byte for byte from `anthropics/skills` at `41bbe19d1a1a` with its `LICENSE.txt`.
- **Result:** a critique of the student and publisher workspaces from screenshots of every screen (a copy of the seeded database, real Chrome at 1600 × 1000) and the design tokens in code. Main findings: the UI is close to the skill's list of generated-design defaults (15 all-caps tracked eyebrows, one radius and shadow on every card, gradient washes, middle-dot meta strings, `→` on buttons, generic marketing copy); Inter is declared but never loaded; no visible keyboard focus in 6 of 8 components; ragged card heights; one date input drives both publishing and the report; the forecast sits apart from the portions it is meant to inform. The full list is in the reply that ran it; nothing was changed yet.
- **Skill change:** none (a vendor copy is never edited). README §8.2 and §13 list it.
- **Lesson for later runs:** a design critique needs pictures: the screenshots showed problems the code alone does not (ragged cards, the same emoji for every main dish, a US-format date next to "Thu 12 Nov").

## 33 · 2026-11-11 · Sprint 4 review: one Minor finding, fixed through the skill

- **Asked:** "Run the Sprint 4 code review", then "fix all problems flagged and log them like the fixed problems found in Sprint 3".
- **Skills:** `code-review` (the review, written to `REVIEW.md`), then `ml-forecasting` (the fix).
- **Result:** the review of `main` at `ce6cbd8` (CI run 43086934117: build 0 warnings, 415/415 tests, coverage 100 %, Newman 127/337 twice, 82 specs, 3/3 end to end) found **0 Critical · 0 Major · 1 Minor**: `SsaDemandForecaster.cs:60` called its catch "the only catch in the module", while `HostInfo.CpuName` in the same project catches too. Checked clean: every `throw` a documented guard, every `catch` deliberate, no system clock in `src/`, no unit of work in a query, no logic in tests, every test name `Given_When_Then`, every one of the 119 Postman requests with its own test script, no `HttpClient` outside the frontend's services, no browser clock, every refusal through `problemMessage`.
- **Fix:** the comment names both catches; 415/415 tests, coverage unchanged.
- **Skill change:** `ml-forecasting` rule 6, which the comment had copied (before/after 10). The review named the gap after its table, as the `code-review` skill asks.

## 34 · 2026-11-11 · The UI redesigned with `frontend-design`: Corporate Memphis on a tray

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

## 35 · 2026-11-11 · Sprint 4 re-review after the redesign: one Minor finding, fixed through the skill

- **Asked:** "Rerun the Sprint 4 review", after the frontend redesign (#66) reopened the sprint; then make the required changes.
- **Skills:** `code-review` (a second Sprint 4 entry in `REVIEW.md`; the first stays as it is), then `frontend-testing` (the fix).
- **Result:** `main` at `a1a7572` (CI run 43101689670: build 0 warnings, 415/415 tests, coverage 100 %, Newman 127/337 twice, 92 specs, 3/3 end to end). **0 Critical · 0 Major · 1 Minor:** the meal ticket's chosen-window block (`cart-panel.component.ts:59`: the start set large, "until" its end, the total, the "every window full" fallback) had no spec. Checked clean against the design rules too: no token left from the old theme (a removed Tailwind class fails silently), no `uppercase`, `→`, `·`, inline style or monospace, every raw colour inside SVG art.
- **Fix:** two specs in `cart-panel.component.spec.ts`; 94/94.
- **Skill change:** `frontend-testing` *Done when* (before/after 11).
