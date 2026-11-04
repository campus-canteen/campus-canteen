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
