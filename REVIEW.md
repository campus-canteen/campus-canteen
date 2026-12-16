# REVIEW.md: code reviews

The [`code-review`](.claude/skills/code-review/SKILL.md) skill's review of `main` at the end of every sprint, newest last (README §13, D26), and the teacher's review of 10 Dec 2026 (D69). Each entry is the skill's summary and table, unchanged, then a **Resolution** table that says, per finding, whether it was fixed (and in which PR) or kept (and why).

## Sprint 2 · 2026-10-28 · `main` at `0406613`

Reviewed: `src/` and `tests/`, judged against `README.md` and `CLAUDE.md`. The fixes followed the Sprint 2 rule: change the skill, then regenerate (`PROMPTS.md`, entries 6 and 7).

### Findings

**Summary:** 0 Critical · 0 Major · 2 Minor (2 findings) in `src/`, `tests/` of CampusCanteen.

| # | File:Line | Severity | Category | Problem | Proposed fix |
| --- | --- | --- | --- | --- | --- |
| 1 | src/CampusCanteen.Domain/MenuItems/IMenuItemRepository.cs:29 | Minor | error handling | The `UpdateAsync` doc promises `Concurrency.Conflict` "when another request changed it since it was read", but `MenuItems` has no concurrency token (`MenuItemConfiguration.cs`; D14 puts `Version` only on `DailyMenuEntry` and `PickupSlot`), so concurrent updates are last-write-wins and a conflict only happens when the item was deleted meanwhile | Change line 29 to "when another request deleted it since it was read; concurrent edits are last-write-wins (D14)", or add a `Version` shadow token to `MenuItem` if R5 should cover dishes too |
| 2 | tests/CampusCanteen.Api.IntegrationTests/Infrastructure/TestClock.cs:7 | Minor | test quality | `TestClock` is copied almost line for line from `tests/CampusCanteen.Api.Tests/Fakes/TestClock.cs:11` (same time zone, `AtLocal`, `MondayMorning`, `Advance`), so a fix in one can silently miss the other | Keep one copy in `tests/Shared/TestClock.cs` linked into both projects with `<Compile Include="..\Shared\TestClock.cs" Link="TestClock.cs" />`, and move `ToCanteenClock()` into an `Api.Tests`-only extension method |

### Resolution

| # | Decision | Skill changed | Regenerated |
| --- | --- | --- | --- |
| 1 | **Doc corrected, no token added.** The brief's hard rule is about stock (portions and pickup slots), which the `Version` on `DailyMenuEntry` and `PickupSlot` already protects. For a dish, last-write-wins is acceptable, now stated in D14 and README §9.2 | `efcore-sqlite-repositories`: an interface doc promises only what the mapping can detect. A conflict comes from the unit of work, and "when another request changed it" is never written for an aggregate without a token | The `UpdateAsync` docs of `IMenuItemRepository` (deleted or name taken meanwhile; edits last-write-wins) and `IDailyMenuRepository` (same rule: a dish or slot changed or removed meanwhile) |
| 2 | **Fixed as proposed** | `unit-testing` (one shared `TestClock`, never a copy per project; `ToCanteenClock()` as an `Api.Tests` extension) and `integration-testing` (use the shared one) | `tests/Shared/TestClock.cs`, linked into both test projects; `Fakes/TestClockExtensions.cs`; both copies deleted |

**After the fixes:**
- `dotnet build`: 0 warnings, and `dotnet format` is clean.
- **225/225 tests** pass (123 + 73 + 29).
- Coverage is unchanged at **100%** (665/665 lines, 232/232 branches, 146/146 methods).
- A second read of both locations confirms that only one `TestClock.cs` is left in the repository, and that no interface doc still promises a conflict that the mapping cannot detect.

## Sprint 3 · 2026-11-05 · `main` at `6328875`

Reviewed: `src/`, `tests/` and `postman/`, judged against README.md, CLAUDE.md and the skills. Checks run by the caller (CI run 41969270186 on `main`): build 0 warnings, format clean, tests 350/350, coverage 100% lines (876/876) and 100% branches (304/304), Newman 308/308 twice.

### Findings

**Summary:** 1 Critical · 0 Major · 1 Minor (2 findings) in `src/`, `tests/` of CampusCanteen.

| # | File:Line | Severity | Category | Problem | Proposed fix |
| --- | --- | --- | --- | --- | --- |
| 1 | src/CampusCanteen.Infrastructure/Persistence/Configurations/OrderConfiguration.cs:17 | Critical | domain invariants | `Order.Status` has no concurrency token, so two transitions of one order that read it as `Placed` both save. On the menu date before 10:00, `CancelOrder` (releases the portions, R8) and `MarkPickedUp` (only saves the order, `MarkPickedUpHandler.cs:35`) can both succeed: the order ends `PickedUp` or `Cancelled`, whichever saved last, while its portions are back in stock, so a later order can take food that was handed out. `MarkPickedUp` and `MarkNoShow` after the window race the same way | Add a `Guid` shadow `Version` concurrency token to `Order` and stamp it in `CampusCanteenDbContext.StampVersions()` with the entries and slots (D14), so the second transition returns `Concurrency.Conflict` (409); add a two-`DbContext` test in `Persistence/EfUnitOfWorkConcurrencyTests` for cancel against pickup |
| 2 | tests/CampusCanteen.Api.IntegrationTests/Infrastructure/ParallelCanteenApiFactory.cs:51 | Minor | test quality | `InDatabaseAsync`, `Clock` (line 34) and the `TimeProvider` swap (line 72) repeat `CanteenApiFactory.cs:29`, `:32` and `:55` line for line, so a change to one host can silently miss the other | Move them into an abstract `CanteenApiFactoryBase : WebApplicationFactory<Program>` with an abstract `ConfigureDatabase(IServiceCollection)`, and derive both factories from it |

Skill gap: `efcore-sqlite-repositories` (mapping rule 7) puts the `Version` token only on `DailyMenuEntry` and `PickupSlot` and states no rule for aggregates whose **status transitions** must not race; finding 1 follows from that.

### Resolution

| # | Decision | Where |
| --- | --- | --- |
| 1 | **Fixed as proposed.** `Order` has a `Guid` shadow `Version` concurrency token, stamped in `StampVersions()` with the entries and slots (D14 extended). A new two-`DbContext` test (cancel against pickup) gets `Concurrency.Conflict` on the second save and the order stays `Cancelled`; with the token removed, the same test fails. Schema change: `Orders.Version`, so delete the local `canteen.db` once (D23). `efcore-sqlite-repositories` mapping rule 7 now covers aggregates with status transitions (`PROMPTS.md`, entry 13) | `fix/sprint-3-review` |
| 2 | **Fixed as proposed.** `CanteenApiFactoryBase` holds the environment, the `DbContext` and `TimeProvider` swaps, `Clock` and `InDatabaseAsync`; `CanteenApiFactory` and `ParallelCanteenApiFactory` only override `ConfigureDatabase` (and add settings or quiet logging) | `fix/sprint-3-review` |

**After the fixes:** `dotnet build` 0 warnings, `dotnet format` clean, **351/351 tests** (133 + 115 + 103), coverage still **100%** (876/876 lines, 304/304 branches), Newman 308/308 twice on a fresh database.

## Sprint 4 · 2026-11-11 · `main` at `ce6cbd8`

Reviewed: `src/`, `tests/`, `postman/` and `frontend/` (`src/app`, `e2e`), judged against README.md, CLAUDE.md and the skills. Checks run by the caller (CI run 43086934117 on `main`): build 0 warnings, format clean, tests 415/415 (133 domain, 33 forecasting, 134 handler, 115 integration), coverage 100% lines (1096/1096) and 100% branches (360/360), Newman 127 requests and 337/337 assertions twice; frontend 82 specs and 3/3 end-to-end.

### Findings

**Summary:** 0 Critical · 0 Major · 1 Minor (1 finding) in `src/`, `tests/`, `postman/`, `frontend/` of CampusCanteen.

| # | File:Line | Severity | Category | Problem | Proposed fix |
| --- | --- | --- | --- | --- | --- |
| 1 | src/CampusCanteen.Forecasting/SsaDemandForecaster.cs:60 | Minor | error handling | The comment calls this "the only catch in the module", but `HostInfo.CpuName` in the same project catches too (`src/CampusCanteen.Forecasting/HostInfo.cs:40`), so a reader looking for every swallowed exception is misled | Change the comment to "The forecaster's only catch: …" (or name both catches), so it stays true while `HostInfo` reads the machine |

Skill gap: `ml-forecasting` rule 6 also calls the SSA catch "the only `catch` in the module", so the misleading comment came from the skill; it should say "the forecaster's only `catch`" and name `HostInfo`'s machine-reading catch as the other one.

### Resolution

| # | Decision | Where |
| --- | --- | --- |
| 1 | **Fixed as proposed.** The comment now says "the forecaster's only catch" and names the module's other one, `HostInfo.CpuName`, which only reads the machine for the log. `ml-forecasting` rule 6 said the same as the old comment and is corrected too, with a rule that a comment counting catches names them all (`PROMPTS.md`, entry 33, before/after 10) | #65 |

**After the fixes:** `dotnet build` 0 warnings, `dotnet format` clean, **415/415 tests** (133 + 33 + 134 + 115), coverage still **100%** (1096/1096 lines, 360/360 branches); a comment-only change, so the committed coverage report needed no regeneration.

## Sprint 4 · 2026-11-11 · `main` at `a1a7572` (re-review after the frontend redesign)

Reviewed: `src/`, `tests/`, `postman/` and `frontend/` (`src/app`, `e2e`), judged against README.md, CLAUDE.md and the skills; Sprint 4 was reopened for the frontend redesign (#66), and the code changed since the first entry is that redesign and the comment fixed in #65. Checks run by the caller (CI run 43101689670 on `main`): build 0 warnings, format clean, tests 415/415 (133 domain, 33 forecasting, 134 handler, 115 integration), coverage 100% lines (1096/1096) and 100% branches (360/360), Newman 127 requests and 337/337 assertions twice; frontend 92 specs and 3/3 end-to-end.

### Findings

**Summary:** 0 Critical · 0 Major · 1 Minor (1 finding) in `src/`, `tests/`, `postman/`, `frontend/` of CampusCanteen.

| # | File:Line | Severity | Category | Problem | Proposed fix |
| --- | --- | --- | --- | --- | --- |
| 1 | frontend/src/app/features/cart/cart-panel.component.ts:59 | Minor | test quality | The meal ticket's chosen-window block, new in the redesign (the `chosen` window's start set large, "until" its end, the total, and "Every pickup window is full" when no window can be chosen), has no spec: `cart-panel.component.spec.ts` covers the empty ticket, full windows, picking a window and checkout only, so the ticket could show the wrong window or lose the total unnoticed | Add two specs to `cart-panel.component.spec.ts`: with `selectedSlot` `12:15:00` the ticket shows `12:15`, `until 12:30` and the cart's total; with every slot full and no `selectedSlot`, it shows "Every pickup window is full" |

Skill gap: `frontend-testing` *Done when* asks that "every changed file under `src/app` has its spec changed with it", but nothing says what to do when a redesign keeps a component's old behaviour and adds new logic to it; the existing specs still passing made the new `chosen` block look covered. The rule should say: logic a change adds (a new `computed`, a new branch in a template) gets its own spec, even when the old specs still pass.

### Resolution

| # | Decision | Where |
| --- | --- | --- |
| 1 | **Fixed as proposed.** Two specs in `cart-panel.component.spec.ts`: a picked window shows its start large, "until" its end and the total (`12:15until 12:30RON 12.50`); with every window full and none picked, the ticket says "Every pickup window is full" and shows no time. `frontend-testing` *Done when* now says that logic a change adds gets its own spec even when the old specs still pass (`PROMPTS.md`, entry 35, before/after 11) | #67 |

**After the fixes:** `npm test` **94/94 specs** (16 files); the API untouched (415/415 tests and 100% coverage on `main`, CI run 43101689670).

## Sprint 5 · 2026-11-25 · `main` at `6c333f5`

Reviewed: `src/`, `tests/`, `postman/` and `frontend/` (`src/app`, `e2e`), judged against README.md, CLAUDE.md and the skills; the code changed since the Sprint 4 re-review (`a1a7572`) read in full (accounts and sign-in, the per-dish forecast, the sold-out refusals, the counter's day of orders, the UI overhaul, the Menus page's published menus), the rest by the six categories' signals. Checks run by the caller (CI run 45631984072 on `main`): build 0 warnings, format clean, tests 776/776 (198 domain, 50 forecasting, 217 handler, 20 tools, 291 integration), coverage 100% lines (1466/1466) and 100% branches (510/510), Newman 222 requests and 560/560 assertions twice; frontend build clean, 525/525 specs in 40 files, end to end 29/29 runs.

### Findings

**Summary:** 0 Critical · 0 Major · 2 Minor (2 findings) in `src/`, `tests/`, `postman/`, `frontend/` of CampusCanteen.

| # | File:Line | Severity | Category | Problem | Proposed fix |
| --- | --- | --- | --- | --- | --- |
| 1 | frontend/src/app/features/counter/counter-page.component.ts:210 | Minor | test quality | The page's load failures have no spec: the settings failing ("The canteen settings could not be loaded. Try Refresh."), today's orders failing, and a menu error other than `DailyMenu.NotFound` rethrown by `menuOf` (line 217) are never answered with an error in `counter-page.component.spec.ts`, which only fails the actions (`Auth.Forbidden` and the refusals of *Mark picked up* and *Mark no-show*); the counter could show a blank page on a failed load unnoticed | Add a `given … fails, when opened, then the banner says so` spec for the settings, for `GET /api/v1/orders?date=` and for `GET /api/v1/daily-menus/by-date/…` answered with a 500, each asserting its message and that *Refresh* stays enabled |
| 2 | frontend/src/app/features/manage/menu-editor.component.ts:157 | Minor | test quality | `setCapacity`, a window's places changed in the editor (E2), runs in no spec: `menu-editor.component.spec.ts` reads the places' values and minimums and adds a window, but never types into a *Places at …* field, so the `PUT` body's changed capacity and Save enabling on that change are untested (only the end-to-end flow types one, on an added window) | Add a spec that types `25` into *Places at 12:00*, expects *Save changes* enabled, saves and asserts `slots[0].capacity` is 25 in the request body |

Skill gap: `code-review` *Context* names the rules as "R1–R14", while README §5 now has R1–R19 (R15–R18 accounts, R19 the sold-out refusals); the reviewer has to find the newer rules by itself. *Context* should name the range without a fixed upper bound, or say R1–R19. Both findings were found only by reading the frontend's per-file coverage, which is reported and not gated (D33): `frontend-testing` already asks for every request and refusal to be asserted, but nothing in its *Done when* says to look at the changed files' coverage before the PR.

### Resolution

| # | Decision | Where |
| --- | --- | --- |
| 1 | **Fixed as proposed.** Two specs in `counter-page.component.spec.ts`: the settings failing shows "The canteen settings could not be loaded. Try Refresh." with *Refresh* usable; today's menu failing with a 500 is not taken for "no menu": the orders request is cancelled with it, the banner says "Today’s orders could not be loaded. Try Refresh." and *Refresh* stays usable. A failing orders request was already covered (`Auth.Forbidden`). | #98 |
| 2 | **Fixed as proposed.** A spec in `menu-editor.component.spec.ts` types 25 into *Places at 12:00*: *Save changes* is enabled and the `PUT` body carries capacity 25 for that window and 20 for the others. The skill gaps are closed too: `code-review` and `cqrs` *Context* name the rules as "R1 to the latest", and `frontend-testing` *Done when* asks to check each changed file's coverage row (`PROMPTS.md`, entry 61) | #98 |

**After the fixes:** `npm test` **528/528 specs** (40 files); both files' statements and functions are now covered except three guards in `menu-editor.component.ts` (lines 171, 178, 184: `Add dish`, `Add window` and `Save changes` return early when nothing is chosen or changed, which their disabled buttons already prevent) and `??` fallbacks for missing names in `counter-page.component.ts`; the API untouched (776/776 tests and 100% coverage on `main`, CI run 45631984072).

## Sprint 6 · 2026-12-02 · `main` at `fae48f7`

Reviewed: `src/`, `tests/`, `postman/` and `frontend/` (`src/app`, `e2e`), judged against README.md, CLAUDE.md and the skills. Everything merged since Sprint 5's entry (`6c333f5`, #100–#133) was read in full: changing an order, the period report, the forecast's accuracy and log export, dish descriptions and allergens, sign-up with an emailed code, the Gmail and SMTP adapters, the counter's refresh, the register page. The rest of the sprint's frontend (tables, charts, chart choice, menu copy, the rail) was checked by the six categories' signals. Checks run by the caller (CI run 46963805771 on `main`): build 0 warnings, format clean, no system clock in `src/`, tests 1071/1071 (267 domain, 57 forecasting, 358 handler, 20 tools, 369 integration), coverage 100% lines (2034/2034) and 100% branches (696/696), Newman 313 requests and 737/737 assertions twice; frontend build clean, 1033/1033 specs in 58 files, end to end 36/36 runs (1 skipped).

### Findings

**Summary:** 1 Critical · 1 Major · 1 Minor (3 findings) in `src/`, `tests/`, `postman/`, `frontend/` of CampusCanteen.

| # | File:Line | Severity | Category | Problem | Proposed fix |
| --- | --- | --- | --- | --- | --- |
| 1 | src/CampusCanteen.Api/Features/Orders/UpdateOrder/UpdateOrderHandler.cs:115 | Critical | domain invariants | `order.Change` reads the clock again (`clock.UtcNow`), after the awaits that load the menu and the dishes, and its result is thrown away (`_ =`). The comment says it "cannot fail here", but `LoadChangeableOrderAsync` checked the cutoff against an earlier instant (line 91). A change sent just before the cutoff that crosses it during those awaits gets `Order.OrdersClosed` from `Change`, which leaves the order as it was. The handler still saves the menu, whose portions and window booking `MovePortionsAsync` and `MoveBooking` already moved. Example: the order drops a dish, the menu releases its portions, the order keeps them, and another student can take them (R4 oversold) | Read the clock once at the start of `TryUpdateOrderAsync` (`var now = clock.UtcNow;`) and pass it to `CanBeChanged` and `Change`. Also replace `_ = order.Change(...)` with a checked `var changed = order.Change(...); if (changed.IsFailure) return changed.Error;` so nothing is saved if it ever fails. Add a handler test where the fake clock crosses the cutoff between the two reads |
| 2 | src/CampusCanteen.Api/Common/Email/GmailApiEmailSender.cs:95 | Major | error handling | A 200 answer to the token request whose body is not JSON (for example a proxy's HTML page) throws `JsonException` from `JsonSerializer.Deserialize<TokenResponse>`. Only `OperationCanceledException` and `HttpRequestException` are caught (lines 53, 58), so asking for a sign-up code answers 500 instead of `Email.SendFailed` (503). The error paths of the same class already handle a body that is not JSON (`Read`, line 158) | Catch `JsonException` around the `Deserialize` call in `AccessTokenAsync`: log `TokenRefused` with "(an answer that is not JSON)" and return `null`, as for an answer without an access token. Add a `TestGmailApi` case that answers the token request with 200 and an HTML body, and expect 503 |
| 3 | frontend/src/app/features/auth/register-page.component.ts:156 | Minor | error handling | `verify()` chains the sign-in after `verifyRegistration` (line 147). When the code verified (the account exists) but the sign-in then fails, the banner says "Your account could not be created. Try again.", which is not true. Trying again answers `Account.RegistrationNotFound` and sends the student back to the details, where sending them again answers `Account.EmailTaken`. `register-page.component.spec.ts` has no spec for a failed sign-in after a verified code | Handle the two requests' errors separately: when the sign-in fails after a 201, route to the student sign-in page (`signInPath`) with a message that the account was created and they should sign in. Add a spec that answers verify with 201 and sign-in with a 500 and asserts that message |

Skill gap: `cqrs` does not say that a handler reads the clock once per request and passes that instant to each domain call, nor that a result discarded with `_ =` must come from a call whose inputs were already checked with the same values. Finding 1 slipped past both rules. `angular-frontend` does not say how to report the second request of a chained pair (`switchMap`) when the first one has already changed state (finding 3).

### Resolution

| # | Decision | Where |
| --- | --- | --- |
| 1 | **Fixed.** `TryUpdateOrderAsync` reads the clock once (`var now = clock.UtcNow;`) and passes that instant to `CanBeChanged` and `Change`, so the order and the menu always change together. The checked `if (changed.IsFailure)` proposed as well was not added: with one instant it can never be taken, and an unreachable branch breaks the 100 % branch gate. `_ =` stays, with a comment that is now true. A handler test moves the fake clock past the cutoff while the dishes are read (`FakeMenuItemRepository.WhileReadingByIds`): without the fix, the order kept 3 portions while the menu gave them back. The `cqrs` rule is in `PROMPTS.md` (improvement 14) | #134 |
| 2 | **Fixed as proposed.** `AccessTokenAsync` reads the answer through `ReadToken`, which returns `null` for a body that is not JSON, logged as `TokenRefused` ("the answer had no access token"). `TestGmailApi.AnsweringTheTokenWithAPage` answers 200 with an HTML page: 503 `Email.SendFailed`, nothing sent or stored (500 without the fix) | #134 |
| 3 | **Fixed as proposed.** A verified code followed by a failed sign-in opens `/sign-in?reason=created`, which says *Your account was created. Sign in with your email and password.* A spec for each page; README §8.5. The `angular-frontend` rule is in `PROMPTS.md` (improvement 15) | #134 |

**After the fixes:** build 0 warnings, format clean; tests **1073/1073** (703 unit, 370 integration), coverage 100% lines (2035/2035) and 100% branches (696/696); `npm test` **1035/1035 specs** (58 files), `npm run build` clean. No route, request or end-to-end flow changed, so Newman and the end-to-end tests are CI's to run. The skill gaps are closed: `cqrs` rule 5 (read the clock once per attempt; `_ =` only after the same values were checked) and `angular-frontend` rule 11 (the second of two chained requests), `PROMPTS.md` entry 87.

## Sprint 7 · 2026-12-09 · `main` at `0f22694`

Reviewed: `src/`, `tests/`, `postman/` and `frontend/` (`src/app`, `e2e`), judged against README.md, CLAUDE.md and the skills. Everything merged since Sprint 6's review fixes (`9fb37ae`, #136–#160) was read for the areas Sprint 7 changed: the cart (routes 35, 36) and `PlaceOrder` removing it, the share of a dish (R29) in `PlaceOrder`, `UpdateOrder` and `SaveCart`, the password routes and the security stamp in the session check (R25, R26), the counter's undo (R27), the sign-in limit (R30), the order's confirmation email (D63), the QR ticket and scanner (D64), dish ratings in the domain, route 42, route 16 and the period report (R31); the rest of the frontend (languages, allergen filter, accessibility) was checked by the six categories' signals. Checks run by the caller (CI run 48371575676 on `main`): build 0 warnings, format clean, no system clock in `src/`, tests 1495/1495 (361 domain, 57 forecasting, 541 handler, 20 tools, 516 integration), coverage 100% lines (2786/2786) and 100% branches (908/908), Newman 419 requests and 963/963 assertions; frontend build clean, 1373/1373 specs in 74 files, end to end 67/67 runs (2 skipped).

### Findings

**Summary:** 0 Critical · 2 Major · 2 Minor (4 findings) in `src/`, `tests/`, `postman/`, `frontend/` of CampusCanteen.

| # | File:Line | Severity | Category | Problem | Proposed fix |
| --- | --- | --- | --- | --- | --- |
| 1 | src/CampusCanteen.Api/Features/Orders/PlaceOrder/PlaceOrderHandler.cs:157 | Major | error handling | The confirmation is sent with the request's `cancellationToken`, after the order is saved (line 121). If the student closes the tab or loses the connection during the send, that token is cancelled, and both senders let the caller's own cancellation through (`GmailApiEmailSender.cs:53` and `SmtpEmailSender.cs:51` catch only `when (!cancellationToken.IsCancellationRequested)`). The handler then throws after the commit: the order is placed, no confirmation is sent, and the log shows an unhandled exception, against D63 and the handler's summary ("whatever happens here the answer is the order") | Pass `CancellationToken.None` to `email.SendAsync` in `SendConfirmationAsync` (each sender's own timeout still bounds the send). Add a handler test with a cancelled token that still sends the email and returns the order |
| 2 | src/CampusCanteen.Infrastructure/Persistence/Repositories/EfPeriodReportReader.cs:144 | Major | domain invariants | `LoadDishRatingsAsync` counts every rating on an order of the period, whatever the order's status. A rating belongs to a picked-up order (R31), but an R27 undo sets the order back to `Placed` and leaves its ratings (another aggregate; "nothing else moves"). Example: the counter marks the wrong student's order picked up, that student rates it, the counter undoes the mark, and the order ends a no-show. Route 30's `thumbsUp`, `ratings` and `likedShare` still count a rating of a meal nobody collected | Add `order.Status` to the join's projection (line 143) and keep only `row.Status == OrderStatus.PickedUp` next to the date filter. Add an integration test: rate, undo, mark no-show, then route 30 counts no rating for the dish |
| 3 | frontend/src/app/core/state/cart.store.ts:261 | Minor | error handling | `checkout` cancels the save still waiting for its delay (`pending`) but not `queued`, the save waiting for the one on its way (line 338). Suppose a save is on its way and another change is queued when the student places the order. `done()` then sends the queued save after `POST /orders` has removed the day's cart (R28), and `SaveCart` stores it again, so route 35 returns a cart for a day that already has an order | In `checkout`, also take `this.queued` (clear it and keep it with `unsaved` for the refusal path), so no save is sent after the order unless the order is refused. Add a spec with a save on its way, a queued change and a placed order that expects no further `PUT /carts` |
| 4 | frontend/src/app/features/counter/qr-scanner.component.ts:48 | Minor | error handling | `Promise.all([this.camera(), this.decoder()])` loses the camera's stream when the decoder's chunk fails to load (offline, or the app redeployed while the page was open). `fail` shows the message, but `this.stream` was never set, so `stop()` stops nothing and the camera stays on, with its light lit, until the page is left | Start the camera first and keep its stream at once (`this.stream = stream`), then load the decoder; on the decoder's failure call `stop()` before `fail(error)`. Add a spec whose decoder rejects and expect the fake stream's tracks stopped |

### Resolution

| # | Decision | Where |
| --- | --- | --- |
| 1 | **Fixed as proposed.** `ReserveAndCommitAsync` calls `SendConfirmationAsync` with `CancellationToken.None`; each sender's own timeout still bounds the send. `FakeEmailSender` now throws for a cancelled token, as both real senders do, so it no longer hides the behaviour. A handler test with a token cancelled from the start places the order and sends the email (it threw `OperationCanceledException` without the fix) | #162 |
| 2 | **Fixed as proposed.** `LoadDishRatingsAsync` keeps only ratings whose order is `PickedUp`; an undone order's ratings stay stored and count again once it is picked up again. An integration test (rate, undo, mark no-show) gives the dish 0 ratings and `likedShare` `null` with the rating still stored (1 rating without the fix). R31 in README §5 and ADR 065 (*As built*) say so | #162 |
| 3 | **Fixed as proposed.** `checkout` takes the queued save with the waiting one, so nothing is saved after the order; a refused order still saves the cart again. Two specs: placed, no further `PUT /carts` (one without the fix); refused, the whole cart saved once the save on its way answers | #162 |
| 4 | **Fixed as proposed.** The scanner keeps the stream as soon as the camera gives it, and a failed load stops it before the message. Two specs, with the decoder failing after and before the camera starts: the track is stopped and the scanner *could not start* (left running without the fix) | #162 |

## Teacher's review · 2026-12-10 · `main` at `d78c26d`

Reviewed by the course's teacher with the teacher's own tooling: static analysis (a TypeScript AST and a C# token engine), duplication, secrets, git hotspots and blame, and a manual reading of every Major finding and every false positive. The build, the tests and the coverage were not run (no .NET SDK in the teacher's sandbox). Grade **9.0 / 10** (88 / 100, A): naming 9, best practices 9, complexity 9, testing 9, architecture 9, security 8, error handling 9, performance 8, dependencies and CI 9, documentation 8. The findings below are the teacher's, translated and shortened; the original report is kept by the team outside the repository. M1 decided on 11 Dec 2026 to fix every one in Sprint 8 (README §12 item 9, D69).

### Findings

**Summary:** 0 Critical · 3 Major · 8 Minor (11 findings), plus Info notes.

| # | File:Line | Severity | Category | Problem | Proposed fix |
| --- | --- | --- | --- | --- | --- |
| MAJ-01 | src/CampusCanteen.Api/Program.cs; Common/Auth/AuthSetup.cs:30 | Major | security | HTTPS is not enforced: no `UseHttpsRedirection` or `UseHsts`, the cookie's `SecurePolicy` is `SameAsRequest`, `Urls` is `http://localhost`. Served without a TLS proxy, the session cookie travels in clear text | Outside Development: `UseHsts`, `UseHttpsRedirection`, `CookieSecurePolicy.Always`; `UseForwardedHeaders` configured explicitly behind a proxy |
| MAJ-02 | frontend/; .github/ | Major | dependencies / CI | No ESLint on the frontend, and nothing scans the packages for vulnerabilities (no Dependabot, `npm audit`, `dotnet list package --vulnerable`) | `angular-eslint` with a CI step; `.github/dependabot.yml` for npm and NuGet; an audit step failing on high |
| MAJ-03 | (git history) | Major | team process | 95.9 % of the commits, 93.4 % of the surviving logic and 94.7 % of the tests are M1's; M2 has no commit: bus factor 1 | Each member implements and presents their own features |
| MIN-01 | Common/Email/GmailApiEmailSender.cs, PickupFolderMailbox.cs; Persistence/Repositories/EfPeriodReportReader.cs, EfDailyMenuRepository.cs; tools/CampusCanteen.Seed/Seeder.cs | Minor | testing | Complex code without dedicated tests | A fake `HttpMessageHandler` for Gmail; tests of the readers on SQLite |
| MIN-02 | frontend/src/app/shared/ui/charts/chart-options.ts:219 | Minor | complexity | `columnChart`: cognitive 17, cyclomatic 15; the file is hotspot number 1 | Extract the series and axes into small functions |
| MIN-03 | frontend/src/app/features/menu/student-menu-page.component.ts:291 | Minor | complexity | `StudentMenuPageComponent.load`: cognitive 12 | Move the choice of the day into the store |
| MIN-04 | 20 Angular components | Minor | best practices | `.subscribe()` with no explicit teardown (mostly HTTP, which completes) | `takeUntilDestroyed()` or `toSignal`, uniformly |
| MIN-05 | Features/Orders/PlaceOrder/OrderConfirmationEmail.cs:80; Domain/Accounts/PendingRegistration.cs:10; Domain/MenuItems/MenuItem.cs:9 | Minor | complexity | Constructors and factories with 7–8 parameters | A parameter record |
| MIN-06 | Persistence/Repositories/EfDailyReportReader.cs:16, EfPeriodReportReader.cs:77 | Minor | performance / readability | EF queries of 57 lines each | Split into named projections |
| MIN-07 | README.md, PROMPTS.md | Minor | documentation | README 330 KB, PROMPTS 249 KB: too large to use | A short README, chapters in `docs/`, the sprints in separate files |
| MIN-08 | src/CampusCanteen.Api/appsettings.Development.json | Minor | security | Development passwords and the TOTP secret in the repository (SYNTHETIC) | Acceptable for synthetic values; cleaner with `dotnet user-secrets` and a generated seed |
| Info | (various) | Info | naming / smells | 28 very short names (`to`, `me`); `SetStatus` without `Async`; two files with a second type; Angular selectors without a dash prefix; 7 non-null assertions; console output in tools; no Dockerfile. Verified false positives: service locators in DI factories, filtered `catch (Exception) when`, test credentials | – |

The teacher's action plan: HTTPS (1 h), Dependabot and audits (1 h), ESLint (2–3 h), the coverage report as a CI artifact (1 h; CI already uploads `coverage-report`, but the teacher did not find it), tests for the Gmail sender and the EF readers (4–6 h), the two refactors (2 h), the docs split (2 h), and each member implementing and presenting their own features.

### Resolution

| # | Decision | Where |
| --- | --- | --- |
| MAJ-01 | **Fixed (F1):** outside Development the API redirects HTTP to HTTPS, sends HSTS and a `Secure` cookie, and trusts `X-Forwarded-Proto` only from configured proxies; Development unchanged (D69, ADR 069 *As built*) | #168 |
| MAJ-02 | **Fixed (F2, F3):** `npm run lint` (ESLint with angular-eslint and typescript-eslint, no error and no warning) runs in CI; Dependabot proposes NuGet, npm and Actions updates weekly, both jobs fail on a high or critical vulnerability (NuGet and npm audits), and both coverage summaries are on every run's page (D69) | #169, #170 |
| MAJ-03 | **Fixed (16 Dec 2026):** of Sprint 8's review items, M5 authored items 3–5 (S1–S3) and F1–F5 and F7; M1 took F6, F8 and F9 so that every finding was fixed this sprint. M2, M3 and M4 each now have merged work of their own: M3 the k6 order-rush test (#196), M2 mutation testing with Stryker.NET (#198), M4 the student's spending (#201). Sprint 9 keeps the spread (one item each where they can). The README's ownership tables stay as they are | #165–#173, #181; #189–#191; #196, #198, #201 |
| MIN-01 | **Fixed:** the report readers' own tests (F4, 11), each email adapter and repository its own test class, Evaluate's report and `EmailedCode` (F7, 98 integration and 18 unit tests; measured with the scope widened, every repository at 100 %), and the Seeder's tests (item 3) | #165, #171, #173 |
| MIN-02 | **Fixed (F6):** `chart-options.ts` split by chart kind (`chart-base.ts`, `bar-charts.ts`, `column-charts.ts`, `line-charts.ts`, `pie-chart.ts`; `chart-options.ts` re-exports them, so no page's import changed), `columnChart`, `lineChart`, `pieChart`, `divergingColumns` and `fillColumns` built from small named parts: no function over cyclomatic 8 or 40 lines; before the commit, a temporary spec compared the old and new builders' whole output over 30 inputs, all equal || #189 |
| MIN-03 | **Fixed (F6):** the day's choice is `chooseMenuDate` (`features/menu/choose-menu-date.ts`, a pure function with 5 specs of its own), and `load` reads fetch → show (`fetch`, `show`) || #189 |
| MIN-04 | **Fixed (F2):** every component subscription ends with its component (`takeUntilDestroyed`, 47 calls in 22 components, two specs prove the cancel); the naming findings fixed | #169 |
| MIN-05 | **Fixed (F5):** at most five constructor parameters (factories set the rest), parameter records, `CancelOrderHandler` and two more handlers split into named steps, `SetStatusAsync`, one type per file, longer names; a model-drift test, committed first, proves the EF model unchanged | #172 |
| MIN-06 | **Fixed (F4):** the three long reader methods split into named projections (`ReportQueries`, no method over 30 lines, every sum still in SQL), after their tests were green on the old code; the period report reads in 4 round trips instead of 7 | #171 |
| MIN-07 | **Fixed (F9):** `README.md` is a 4 KB front page (quick start, team, the chapters); §1–§18 are one file each in `docs/readme/`, numbered as before, each sprint in `docs/sprints/`, the skill log in `docs/prompts/` (an index, one file per sprint, the skill improvements), `PROMPTS.md` a pointer; moved word for word (a script checked that the pieces rebuild both files and differ only in heading levels and link targets), every relative link checked; section, rule, decision and entry numbers unchanged (ADR 069 *As built*) || #191 |
| MIN-08 | **Fixed (F8):** no password or TOTP secret in a tracked file; `--dev-accounts` (the Seed tool) generates them per machine into gitignored `.dev-accounts.json` and Newman's globals, CI per run (masked); the API reads the file in Development and stops with the command when it is missing, and existing accounts take its values at the next start; the e2e tests and both collections read the same values (ADR 069 *As built*) || #190 |
| Info | **Fixed:** short names, `SetStatusAsync`, one type per file (F5); non-null assertions, the frontend's short names and predicates (F2). **Kept:** the service-locator and catch-all signals (false positives, the teacher's own check); console output in Seed, Evaluate and `check-i18n.mjs` (command-line tools); `button[ccButton]`-style attribute selectors (consistent on purpose); `DishRating.Liked` (the API's `liked` and a column); no Dockerfile (no hosted deployment; M1 kept it out again on 15 Dec, and the front page says where CI's results are instead, #192) | #169, #172; ADR 069 |

## Sprint 8 · 2026-12-16 · `main` at `3537577`

Reviewed: `src/`, `tests/`, `postman/` and `frontend/` (`src/app`, `e2e`), judged against the README (`docs/readme/`), CLAUDE.md and the skills. Everything merged since the teacher's review (`d78c26d`, #163–#202) was read for the areas Sprint 8 changed: the wallet and its ledger, the counter's top-up and payout, the card top-up and Stripe's webhook (R33–R35, D66, D67), the profile, the data export and the account's deletion (R36, R37), the administrator's students, the notifications, the waitlist and the background service (R39–R42, D70), the student's spending (R38), HTTPS outside Development, and the tests that came with them, plus the k6 script and the Stryker setup (D71, D72). The signals were run over the whole repository (`throw` in handlers, a unit of work in a query or a repository in an endpoint, `Guid.NewGuid`, a mocking library, logic in a test body, test names against `Given_When_Then`, every Postman request's status check, the browser's clock, `HttpClient` outside `core/api`, `waitForTimeout`). Checks run by the caller: build 0 warnings, format clean, tests 1397 unit and 955 integration passed, coverage 100 % lines (3992/3992) and 100 % branches (1321/1321), Newman 596 requests and 1345 assertions passed twice on one database, k6 thresholds passed, frontend lint clean, 1737 specs passed, i18n 986/986, end to end 81 passed and 2 skipped. Hosted CI could not run (the month's free Actions minutes were used up), so every check ran locally.

### Findings

**Summary:** 0 Critical · 0 Major · 2 Minor (2 findings) in `src/`, `tests/`, `postman/`, `frontend/` of CampusCanteen.

| # | File:Line | Severity | Category | Problem | Proposed fix |
| --- | --- | --- | --- | --- | --- |
| 1 | src/CampusCanteen.Api/Features/Accounts/DeleteMyAccount/DeleteMyAccountHandler.cs:37 | Minor | domain invariants | R30 limits wrong passwords only at sign-in and in the reset (`SignInHandler`, `ResetPasswordHandler` are the only handlers that use `SignInThrottle`). Two more handlers check the account's current password with no limit and no count: here (R37) and `ChangePassword` (`ChangePasswordHandler.cs:34`, R26). Someone holding a student's session (a shared computer left signed in) can try passwords on those two routes without ever being locked, and a right guess is the password of every other session | Inject `SignInThrottle` in both handlers: refuse with `Account.TooManySignIns` while the email is locked, count a wrong current password with `Failed`, clear it on success. Say in R30 that the limit covers every check of the account's own password, and add a handler test per route (five wrong passwords, then the right one refused) |
| 2 | tests/CampusCanteen.Api.Tests/Features/Auth/SignIn/SignInHandlerTests.cs:184 | Minor | test quality | A `for` loop in the test body sends five wrong administrator codes; when one of them fails for another reason the test names none of them. Same at tests/CampusCanteen.Api.IntegrationTests/Features/Auth/SignIn/SignInEndpointTests.cs:170 (a `foreach` over three emails inside the test) | Move each loop into a helper whose name says what it does, as `FailAsync` does in `SignInEndpointTests.cs:181` and `LockTheSignIn` in `ResetPasswordHandlerTests.cs:34` |

### Resolution

| # | Decision | Where |
| --- | --- | --- |
| 1 | **Fixed as proposed, with one change.** `ChangePassword` and `DeleteMyAccount` take `ISignInThrottle`: a locked email is refused before the password is checked, a wrong current password counts, a right one clears the count (a deletion leaves nothing to clear), and both routes answer 429 with `Retry-After`. The throttle gets email-only reads (`LockedFor(email)`, `Failed(email)`), because these routes know no client address and the address count of requests without one is shared by all of them. R30, R26, R37, route 39 and 52's errors, §11 and ADR 062 (*Amended*) say so. 8 unit tests (the handlers and the throttle) and 2 integration tests (five wrong passwords, then the right one: 429, `Retry-After`, nothing changed) | #203 |
| 2 | **Fixed as proposed.** The loops became `WrongAdministratorCodesAsync` (`SignInHandlerTests.cs`) and `FailOnceEachAsync` (`SignInEndpointTests.cs`) | #203 |
