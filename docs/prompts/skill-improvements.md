*[The skill log](README.md) · the evidence of skills improved after bad output*

# Skill improvements (before → after)

*Filled in when a skill produces wrong output and we fix the skill: the rule before, the bad output it produced, the rule after, and the result of the re-run.*

## 1 · `cqrs`: check cross-aggregate rules before changing the aggregate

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

## 2 · `efcore-sqlite-repositories`: child relationships must be required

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

## 3 · `unit-testing`: the coverage filter must not drop the handlers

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

## 4 · `unit-testing`: unreachable code (test the guard, exclude only EF-only constructors)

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

## 5 · `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`: found by `code-review`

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

## 6 · `efcore-sqlite-repositories`: a status state machine needs a concurrency token too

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

## 7 · `frontend-testing`: the test bootstrap's package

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

## 8 · `ml-forecasting`: no data is not zero demand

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

## 9 · `ml-forecasting`: one `MLContext` per call, and only native-load failures caught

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

## 10 · `ml-forecasting`: a comment that counts catches names them all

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

## 11 · `frontend-testing`: logic a change adds gets its own spec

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

## 12 · `angular-frontend`: what grows in waits for its content

**Before** (*Context*, `motion.ts`): `countUp` only; UI5's first `arrived()` was "true on the frame after the component first renders".

**Bad output it produced.** The hero band is created before the menu loads; `arrived()` turned true at once, so when the menu came the ring and the bar were drawn at their values and nothing grew in. The specs passed (they set every input before the first render); the mid-motion shot at 1440 px showed the pans filling but the ring and the bar already full.

**After:**

> "`arrived(ready?)`, true on the frame after the component rendered with its content … content a component receives after it is created (the hero band's menu) passes `ready`, or its elements are created already full and nothing grows in."

**Re-run:**

```text
motion.spec.ts: + "given motion and content that is not there yet, when it comes, then the thing arrives on the frame after it renders"
npm test 750/750; mid-motion shot: the ring part-way round, the bar part-way across
```

## 13 · `cqrs`: a slice's name must not match a coverage exclusion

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

## 14 · `cqrs`: one instant per attempt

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

## 15 · `angular-frontend`: the second of two chained requests

**Before** (rule 11):

> "One banner at a time per page: a success clears the last error and an error clears the last success (a private `notify(message, error = '')`). …"

**Bad output it produced.** The register page chains `verifyRegistration` and `signIn` with `switchMap` and handled one `error` for both. A sign-in that failed after the account was made said *Your account could not be created. Try again.*, which was not true; trying again answered `Account.RegistrationNotFound`, and sending the details again `Account.EmailTaken` (Sprint 6 review, finding 3).

**After:**

> "… When two requests are chained (`switchMap`) and the first one changes state, a failure of the second never says the first failed: the page knows the first succeeded (a flag set in `tap`) and says what is now true (…)."

**Re-run:** `register-page.component.spec.ts` *given the code verified, when the sign-in after it fails, then the sign-in page opens saying the account was created* passes; 1035/1035 specs.

## 16 · `angular-frontend`: an attribute with an interpolation is not marked

**Before** (rule 17):

> "In a template: `i18n="@@<area>.<page>.<what>"` on the element, `i18n-<attr>="@@…"` for an attribute (`aria-label`, `title`, `placeholder`) or a component's static text input (…)."

**Bad output it produced.** L4 turned every `[attr.aria-label]="'Edit ' + dish.name"` into `aria-label="Edit {{ dish.name }}" i18n-aria-label="@@dishes.editNamed"`. `npm run build` and `npm run i18n:check` passed; 115 specs failed with `NG0303: Can't bind to 'aria-label' since it isn't a known property of 'ul'`, because Angular binds a translated attribute that holds an interpolation as a property.

**After:**

> "**An attribute with an interpolation is never marked** (…): write a function of the value with `$localize` and bind `[attr.aria-label]` (`LABELS` in the manager's components, `deactivateNamed` on the staff page). **A plural is a whole message:** (…)."

**Re-run:** the 18 names became `LABELS` functions with named placeholders (`{$name}`, `{$day}`, `{$time}`); 1101/1101 specs.

## 17 · `angular-frontend`: numbers and limits in the language

**Before** (rules 3 and 17):

> "Exception: a code whose API `detail` already says what to do and carries a limit the API sets (…) keeps the detail, so the UI never hardcodes the limit." Rule 17 said nothing about how a number is written.

**Bad output it produced.** The accuracy's KPI tiles read *6.3* in Romanian and French, where *6,3* is right, and `Report.PeriodTooLong` showed the API's English *The period cannot exceed 92 days.* on a Romanian page; `Forecast.NotEnoughHistory`'s message wrote *at least 5* itself, while the API's minimum is its own setting (the accuracy needs 5 to 20).

**After:**

> Rule 3: "… Where the UI must say it in the language (D57), the message goes into `numbered` with the numbers read from the detail, falling back to the detail when they cannot be read (…); the message never writes the number itself." Rule 17: "**Every number the UI writes follows the locale:** `formatNumber(value, LOCALE_ID, …)` or the `ron` pipe, never `${value}` or `{{ value }}` for a number that can have decimals (…)."

**Re-run:** `kpi.component.spec.ts` *given a value with a decimal, when shown, then it is written in the locale* reads *6,3* under `ro`; `api-error.spec.ts` words both codes with the API's numbers and falls back to the detail; 1110/1110 specs.

## 18 · `cqrs`: a list element in a request body is a value type

**Before** (rule 7): nothing about the elements of a list in a request body. `MenuEntryRequest` and `PickupSlotRequest` were value types with a comment saying why, but the rule lived only in those comments.

**Bad output it produced.** `SaveCartLineRequest` came out as a `sealed record` class, as `PlaceOrderLineRequest` is. `{"lines": [null]}` reached `SaveCartRequest.ToCommand` as a null reference and answered 500 `Server.Unexpected`.

**After:**

> "**A list element in a request body is a `readonly record struct`** (`MenuEntryRequest`, `SaveCartLineRequest`): a `null` element then fails JSON binding (400 `Request.Malformed`); as a class it reaches `ToCommand` as a null reference, a 500."

**Re-run:** `SaveCartEndpointTests` *given a null line, when saving a cart, then 400 Malformed* passes; 416/416 integration tests.

## 19 · `angular-frontend`: a delayed save goes before a reload

**Before** (rule 10): "Root-level state only in `core/state/`: the cart (`CartStore`). `localStorage` only from a store there, wrapped in `try`/`catch`. (…)" Nothing about a store that saves to the API later than the change.

**Bad output it produced.** C2's `CartStore` saved 500 ms after the last change, and sign-out sent a waiting save first, but the language switch did not: `languages.e2e.ts` added a dish, opened Profil and chose French within half a second, the reload dropped the waiting save and the French menu showed *Ajouter au ticket* (desktop and phone). With the switch sending the waiting save first, the test still failed once in four runs: the save had already gone out, `saveNow` found nothing waiting and the reload cancelled the request on its way.

**After:**

> "**A store that saves to the API after a delay** (the cart, D60) sends a save still waiting, and waits for one on its way, before anything that ends the page or the sign-in: signing out and the language switch's reload go through `saveNow()` first (…)."

**Re-run:** `cart.store.spec.ts` *given a save on its way, when saving now, then it answers only once that save has answered* and `language-switch.component.spec.ts` *given a cart change waiting to be saved, when pressing Română, then the cart is saved first and the page reloads after* pass; the e2e suite passed twice on one database, the languages test included.

## 20 · `integration-testing`: a stock test within the share

**Before:** nothing about R29: a sold-out test asked 11 of a menu's 10 portions.

**Bad output it produced.** With R29 those tests answered 422 `Order.TooManyPortions`. Giving them a factory with the share at 100 % was not enough: an order may never hold more than the dish's total, so *11 of 10* is still refused before the stock is checked.

**After:**

> "**The share of a dish (R29, D61):** (…) A test about stock (R4) or the demand turned away (R19) that needs more takes `new CanteenApiFactory(CanteenApiFactory.WholeDishShare)` (…) **and** lets another order take portions first: even at 100 % an order may not hold more than the dish's total, so *11 of 10* is `Order.TooManyPortions`, never `DailyMenu.SoldOut`."

**Re-run:** 423/423 integration tests.

## 21 · `postman-newman`: the collection's own line ends

**Before** (*Editing the file*): "`json.dump(c, f, indent=2, ensure_ascii=False)` plus a final newline, LF endings".

**Bad output it would have produced.** The working copy holds the collection with CRLF line ends: an LF dump rewrites every line, the whole-file reformat the skill's next sentence warns about. Checking first that a load and dump gives back the same bytes showed it before anything was written.

**After:**

> "`json.dumps(c, indent=2, ensure_ascii=False)` with CRLF line ends and a final CRLF, as the working copy holds it; the load-and-dump round-trips the file byte for byte, so check that first"

**Re-run:** `git diff --stat` shows only the changed requests.

## 22 · `angular-frontend`: add translations as text

**Before** (rule 17): nothing about how to edit the translation files.

**Bad output it would have produced.** Loading `messages.fr.json` and writing it back with `json.dumps` turns the one no-break space the file keeps as the escape `\u00a0` into the character itself: a changed line in a file where only four lines were added. A check that the load and dump give back the same bytes caught it before anything was written; `messages.ro.json` round-trips.

**After:**

> "**Add translations as text**, as new lines before the file's closing braces: `messages.fr.json` keeps one no-break space as the escape `\u00a0`, so loading and re-dumping it with `json.dumps` rewrites a line nobody changed (S1)."

**Re-run:** `git diff` of `messages.fr.json` shows only the four new lines; `npm run i18n:check` 739 of 739.

## 23 · `angular-frontend`: a CommonJS package one page needs

**Before** (rule 14): "A new npm dependency only with a reason in the PR; versions are pinned (…)", nothing about how to load it.

**Bad output it produced.** `const { create } = await import('qrcode')` passed every spec (Vitest loads the CommonJS module with its names) and drew no QR code in the browser, where the bundler hands the exports over as `default`: `t is not a function`, caught and shown as an empty box.

**After:**

> "A package only one page needs is imported with `await import('<pkg>')` inside a token's factory, so it is a lazy chunk; a CommonJS one goes in `angular.json`'s `allowedCommonJsDependencies` with its own CommonJS dependencies (the build names them), and its exports arrive as `default` from the app's bundler but as the module itself in Vitest: `const { create } = module.default ?? module`"

**Re-run:** the QR e2e test finds the code on the ticket on all three projects.

## 24 · `frontend-testing`: projected content exists while the dialog is closed

**Before** (*Dialogs*): how a spec opens and closes `cc-dialog`; nothing about its content's life.

**Bad output it produced.** The counter's scanner, projected into `cc-dialog`, was created with the page: the camera started on load, read the code and emitted before *Scan ticket* was pressed, and the dialog then opened on a scanner that had stopped. The specs' camera never resolved, so none of them saw it; the e2e run did.

**After:**

> "a counter (`cameraAsked`) proves the camera starts only when *Scan ticket* opens the dialog, since **projected content is created with the parent even while `cc-dialog` is closed**" (and in `angular-frontend`'s *Context*: such a child goes inside the page's own `@if (open)`)

**Re-run:** the counter page's specs (59) and the QR e2e test, green.

## 25 · `angular-frontend`: an accessible name starts with the words in view

**Before** (rule 17, *Languages*): "an accessible name that holds a dish, a day or a time is a function in a `LABELS` object per file"; nothing about its words.

**Bad output it produced.** A button reading *Reset password* was named *Reset the password of Ana*, *Make manager* was *Make Ana manager*, *Copy to…* was *Copy the menu of Wed 4 Nov to another day*, and the two *Make…* names in French the same way: someone who speaks to their computer says the words they see, and no such button exists (WCAG 2.5.3). The counter's *Undo* kept its name while it read *Saving*. axe's `label-content-name-mismatch` found them once it ran.

**After:**

> "**An accessible name starts with the words in view** (2.5.3): an `aria-label` that adds whose button it is puts the visible text first (*Reset password for Ana*), in every language; a button that reads *Saving* for a moment drops its `aria-label` for that moment"

**Re-run:** the names reworded in en, ro and fr with their specs and three e2e locators; `accessibility.e2e.ts` and the 36 state scans, green.

## 26 · `angular-frontend`: a bare `href="#…"` under `<base href="/">`

**Before** (*Context*): "`index.html` needs `<base href="/">` or a two-level URL loads a blank page"; README §8.5 said "a skip link leads to the content".

**Bad output it produced.** Both shells had `<a href="#content">`. With the base it is `/#content`: on `/week`, `/orders` or `/manage/dishes` *Skip to content* loaded the home page instead (WCAG 2.4.1). No spec pressed it and axe cannot tell. The end-to-end test written first (Tab, Enter on `/week`) failed with the page on `/`.

**After:**

> "**Never a bare `href="#…"`:** with `<base href="/">` it is `/#…` and leaves the page (the skip link did, on every page but the menu). Move the focus in script (`focusContent`, `focusWhenRendered`)."

**Re-run:** `cc-skip-link` with its spec; `navigation.e2e.ts`'s skip-link test, green on the desktop and the phone.

## 27 · `angular-frontend`: the focus after a control is replaced, and room for its ring

**Before** (rule 13): "a 2 px focus ring in the text colour on every control; touch targets at least 44 px"; nothing about where the focus goes or what cuts the ring.

**Bad output it produced.** Pressing *Delete* swapped the button for *Delete for good?* and *Keep* and the focus fell to the page; the same after the counter's *Mark picked up*, the cart's last *One less*, a dish's *Edit* and a form's next step. And the ring was cut where a frame scrolls or clips: *Show as* (`overflow-hidden` for its corners), the menu's days, the pickup windows, a scrolled table's last column. My first fix for the days, padding and `scroll-padding`, did not hold: the browser left the last day 1 px from the edge.

**After:**

> "**The focus is never left on nothing.** A control that is replaced when pressed (…) moves the focus to what replaced it with `focusWhenRendered`; after an answer from the API, with `{ ifLost: true }` (…). A delete's second click puts the focus on *Keep*, never on the delete." and "**Room for the focus ring** (2 px, 2 px away): a row or column of controls that scrolls gets padding on every side and `ccFocusRoom` (`scroll-padding` does not do it …), and a frame that holds controls does not use `overflow-hidden` to round its corners."

**Re-run:** specs of each swap (`document.activeElement`) and of `ccFocusRoom` and the table frame; the keyboard walks of every area at 360 and 1280 px report every stop's ring whole.

## 28 · `efcore-sqlite-repositories`: a nested projection's subquery on SQLite

**Before** (*Read interfaces*): "Every read is `AsNoTracking()` and `Select`s straight into the interface's records"; nothing about what a subquery inside a nested collection may refer to.

**Bad output it produced.** `EfStudentOrdersReader` read each line's rating with `context.DishRatings.Where(rating => rating.OrderId == order.Id && …)` inside `order.Lines.Select(...)`. SQLite cannot run the SQL `APPLY` this needs, so `GET /api/v1/me/orders` answered 500 for every student, even one with no orders. It built and passed the unit tests; five integration tests failed.

**After:**

> "**A subquery inside a nested projection refers only to the row it is in** (the line, through its own key, `EF.Property<Guid>(line, "OrderId")`), never to the outer row (`order.Id`): that needs SQL `APPLY`, which SQLite does not have …"

**Re-run:** `GetMyOrdersEndpointTests`, 7 of 7, then the whole suite.

## 29 · `frontend-testing`: `--include` compiles only the specs it names

**Before** (*Context*): "Measure one frontend area with `npx ng test --watch=false --coverage --include "<glob>"`"; nothing about what it leaves out.

**Bad output it produced.** RT2 added `liked` to `StudentOrder`'s lines. `ng test --include` over the changed areas passed 346 specs, while seven specs elsewhere (the cart store, the ticket, the menu page) built order lines without `liked` and no longer compiled. Only the full `npm test` showed it.

**After:**

> "**`--include` compiles only the specs it names:** `npx ng test --include <glob>` passed a model change that left seven other specs not compiling (…); only the full `npm test` builds every spec, so run it before calling a change done."

**Re-run:** `npm test`, 1373 of 1373 in 74 files.

## 30 · `efcore-sqlite-repositories`: a child list the domain keeps in order

**Before** (*Repository and unit-of-work contract*): "Reads used by commands (`GetByIdAsync`, `GetByDateAsync`) are **tracked** and `Include` the children."

**Bad output it produced.** `EfWalletRepository.GetByStudentIdAsync` used `Include(wallet => wallet.Entries)`. `Wallet.Entries` says "oldest first", but SQLite returns child rows in no fixed order, and `EfWalletRepositoryTests` read a charge before the top-up it followed, once in a full run.

**After:**

> "**When the domain promises an order for a child list** ("oldest first", a ledger), the `Include` orders it (`Include(w => w.Entries.OrderBy(e => e.CreatedAtUtc).ThenBy(e => e.Id))`) …"

**Re-run:** the wallet's integration tests three times in a row, then the whole suite, 1798 of 1798.

## 31 · `angular-frontend`: a hint never blocks on what was not read

**Before** (rule 1): "A hint (disabled *Add to cart*, *closed* label, *full* slot) is computed only from data the API returned"; nothing about a hint whose data is missing.

**Bad output it produced.** The ticket's first `payBlocked` was "the wallet pays and the balance is short *or unknown*". When `GET /me/wallet` failed, a student changing a wallet order could not save, even to take a dish off and get money back.

**After:**

> "**A hint never blocks on what was not read:** with the data missing (a balance that failed to load) the button stays enabled and the API decides …"

**Re-run:** `cart-panel.component.spec.ts`: *Save changes* with no balance read, and with a change that costs less on an empty wallet.

## 32 · `angular-frontend`: the column people came for, on a phone

**Before** (rule 13): "a list of records is a semantic `<table>` … at every width, scrolling sideways in its frame with `stickyFirst` on a phone"; nothing about what must be in view before scrolling.

**Bad output it produced.** The wallet's history had *When*, *What* and *Amount*, with *When* sticky: at 360 px the two first columns filled the frame and no amount showed. Every spec and the axe scan passed.

**After:**

> "**On a phone, the column people open the page for is in view without scrolling:** a secondary value (the time, an order's link) goes on a second line of the first cell instead of taking a column …"

**Re-run:** the same shots in Romanian and French at 360 px: each amount in view.

## 33 · `cqrs`: a route that reads the body itself

**Before** (rule 7): nothing about a request whose exact text matters, or about how much of a body an open route reads.

**Bad output it produced.** The webhook's first version took its size limit from `RequestSizeLimitAttribute`, and a larger body answered 413 without a `code`. No test could see it: the integration tests' server does not enforce the limit.

**After:**

> "**A route that reads the body itself** (a webhook, whose signature covers every byte) binds it in the request's static `BindAsync(HttpContext)` … and, being open to anyone, sets `.WithMetadata(new RequestSizeLimitAttribute(bytes))`; over it is 413 `Request.TooLarge`. Kestrel enforces that, the integration tests' server does not: try it once with `curl`."

**Re-run:** `RequestErrorsTests` for the code, and 300 KB posted to the running API: 413.

## 34 · `cqrs`: a body on a `DELETE`

**Before** (rule 7): nothing about the method of a route with a body; every body so far was on a `POST` or a `PUT`, where minimal APIs infer it.

**Bad output it produced.** `DeleteMyAccount`'s endpoint took `DeleteMyAccountRequest request` as `ChangePassword`'s does. The API refused to start ("Body was inferred but the method does not allow inferred body parameters"), so every integration test failed, not only the route's.

**After:**

> "**A `DELETE` (or `GET`) with a body** names it `[FromBody]`: minimal APIs never infer a body for those methods and refuse to start (…, P1's `DeleteMyAccount`)."

**Re-run:** the route's 7 integration tests and the route matrix green; Newman's `DELETE` requests with a raw body green twice.

## 35 · `angular-frontend`: a money tile's width, and the total beside its period

**Before** (rule 13): "**On a phone, the column people open the page for is in view without scrolling:** a secondary value (the time, an order's link) goes on a second line of the first cell instead of taking a column"; nothing about a table whose columns are all amounts, nor about how wide a KPI tile is once it holds an amount (the tiles held counts, two across on a phone).

**Bad output it produced.** Spending's first shots at 360 px. With two tiles across, an amount with its unit ran out of the average's tile: the page was 389 px wide. The months table read month, by wallet, at the counter, total, and the total was out of the frame. The build passed; no spec or scan measures a width.

**After:**

> "In a table of money by period, the total comes right after the first column, before its parts, for the same reason (Spending's months). **A `cc-kpi` with `money` needs about 15 rem for a four-digit amount** (…): never two across at 360 px, nor three across below `lg` in a 900 px page."

**Re-run:** the shots again at 360, 640 and 1440 px, in the three languages and the dark theme: every amount inside its tile, and each month's total in view at 360 px.

## 36 · `frontend-testing`: a field typed in a spec before the form has wired it

**Before** (rule 7): "After setting an input, clicking or flushing a request, call `fixture.detectChanges()` (or `await fixture.whenStable()`) before reading the DOM."; nothing about typing into a field.

**Bad output it produced.** The Spending page's spec of "dates typed before the clock answers are kept" set a date field's value and dispatched `input` straight after the first `fixture.detectChanges()`. The value was dropped without an error, the page asked for its default period, and the spec failed though the page was right; a throwaway spec confirmed the cause.

**After:**

> "**A field typed in a spec** (`field.value = '…'; field.dispatchEvent(new Event('input'))`) reaches the page only once the form has wired it: a form with `ngModel` does that a microtask after the first render, so `await fixture.whenStable()` after the first `fixture.detectChanges()` and before typing …"

**Re-run:** `spending-page.component.spec.ts`, 64 of 64, then `npm test`, 1673 of 1673 in 90 files.

## 37 · `angular-frontend`: a button that stays, a chart's forms, an average of money, a default that hides

**Before:** rule 12's exception named only "a button that stays in place to be pressed again (the order page's thumbs, RT2)"; rule 13 said a statistic is "a `cc-chart` with a spec from an option builder" and nothing about two forms of one chart; rule 17 said how a number is written, not how money is worked out; rule 8 said a default never overwrites what was typed, not what to do when the default leaves something out.

**Bad output it produced.** The Spending page, found by three reviews before its PR. *Show spending* copied the Reports form's `[disabled]="loading() || …"`: pressed from the keyboard, the focus fell to the document and stayed there after the answer. *Side by side* was `groupedBars(config)`, columns, beside a default `stackedBar` of bars down the side: the form switch swapped the axes, and at 360 px six months showed two names, none under the only bar. The average was `Math.round((total / orders) * 100) / 100`: 4.35 RON over 2 orders read 2.17. And the page, opened from the Wallet page one tap after a payment for tomorrow, showed none of it and did not say why: the period ends today and an order counts on its menu date (R38).

**After:**

> "**A form that is sent again and again with other values is the same case** (a period's *Show spending* …): `[disabled]` only for the missing input, `[attr.aria-disabled]="loading() ? true : null"` for the wait, and the disabled look through `aria-disabled:` classes on that button." (rule 12)
>
> "**The forms of one chart never turn it:** beside `stackedBar` (categories down the side), *Side by side* is `groupedBars({ ...config, horizontal: true })`, as on Today and in the day report." (rule 13)
>
> "**Money the UI works out is worked out in whole cents:** `Math.round(Math.round(total * 100) / orders) / 100` … a sum goes through `roundCents`." (rule 17)
>
> "**When the default can leave out what the person just did, the page says so:** … the intro says what a day is counted by and the empty state says what to move." (rule 8)

**Re-run:** the cited shots again at 360 and 1280 px in the three languages: every month named beside its bars in both bar forms, the focus on the button before, during and after a held request, the new words in the intro and the empty box; `spending-page.component.spec.ts`, 75 of 75.

## 38 · `frontend-testing`: ties in a rounding's cases, a sorted list's source, a button that only waits

**Before** (rule 3): "Assert what the user sees or what the API receives: rendered text, a button's `disabled`, the request's method, URL, params and body."; *Done when* asked for a spec of the focus only for "a control that is replaced when pressed".

**Bad output it produced.** The Spending page's 64 specs passed with three faults in it. The average's nine cases held one tie, 0.05 over 2, which happens to round up, so 4.35 over 2 giving 2.17 was never seen. The spec of the months and dishes "in another order" read only the rendered rows, which are the same whether the page copies the API's arrays or sorts them in place. And the button's wait was asserted as `disabled` true, which is the fault itself: the focus it drops is not seen in jsdom, where a button that turns `disabled` stays `document.activeElement`.

**After:**

> "**A table of cases for a rounding holds the ties binary floating point gets wrong** (`[4.35, 2, 2.18]`, `[1.15, 2, 0.58]`, `[2.01, 2, 1.01]`) … **A spec of a list the page sorts also keeps the flushed arrays and asserts their order after the render**" (rule 3)
>
> "a button that stays while its request runs … has one that reads, with the request open, `disabled` false, `aria-disabled` `true` and the button still `document.activeElement` …; the flow adds `toBeFocused()` after the answer, which the real browser fails." (*Done when*)

**Re-run:** `spending-page.component.spec.ts`, 75 of 75 (the three new tie cases and the wait's spec fail on the page as it was), then `npm test`, 1684 of 1684 in 90 files.

## 39 · `unit-testing`: stand on the boundary and mix the list

**Before** (rules 1–8): nothing about where a test of a limit or of a rule over a list must stand.

**Bad output it produced.** Tests that reached 100 % of lines and branches but let Stryker.NET change `<` to `<=` in six limits (a menu total equal to what is reserved, a slot's capacity equal to what is booked, an email of exactly 254 characters, a refund of exactly the charge, 10 forecast days, 20 accuracy days) and `Any` to `All` in four rules over a list (the ratings of a request, a cart's window, a menu's kept dishes) without one test failing: each limit was tested one past it only, each list with one item.

**After:**

> "**Stand on the boundary and mix the list** (D71): a limit is tested **at** the limit on the allowed side as well as one past it, and a rule over a list gets a list with the bad item **among good ones**, since `Any` → `All` cannot be seen with a list of one."

**Re-run:** the 28 tests of entry 125; domain 82.45 % → 84.05 %, handlers 92.16 % → 93.54 %.

## 40 · `cqrs`: a route that asks for the current password again goes through the throttle

**Before:** R30's limit was written for sign-in and the reset; nothing said that every other place that verifies the account's own password (`ChangePassword`, `DeleteMyAccount`) needs it too.

**Bad output it produced.** Two routes let someone holding a student's open session guess the password without a limit; the Sprint 8 review found it (#203). The first fix also used the throttle's per-address count with no address, which would have locked every request without a known address.

**After:** the *Context* rows of `ChangePassword` and `DeleteMyAccount` name the check (a locked email is refused before the password is read, a wrong one counts, a right one clears) and the email-only reads of `ISignInThrottle`, so a new route that verifies a password copies the pattern.

**Re-run:** the 10 tests of entry 126.

