# REVIEW.md: code reviews

The [`code-review`](.claude/skills/code-review/SKILL.md) skill's review of `main` at the end of every sprint, newest last (README §13, D26). Each entry is the skill's summary and table, unchanged, then a **Resolution** table that says, per finding, whether it was fixed (and in which PR) or kept (and why).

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
| 1 | **Fixed as proposed.** Two specs in `cart-panel.component.spec.ts`: a picked window shows its start large, "until" its end and the total (`12:15until 12:30RON 12.50`); with every window full and none picked, the ticket says "Every pickup window is full" and shows no time. `frontend-testing` *Done when* now says that logic a change adds gets its own spec even when the old specs still pass (`PROMPTS.md`, entry 35, before/after 11) | `docs/sprint-4-rereview` |

**After the fixes:** `npm test` **94/94 specs** (16 files); the API untouched (415/415 tests and 100% coverage on `main`, CI run 43101689670).
