---
name: unit-testing
description: Writes xUnit + FluentAssertions 7 unit tests for the CampusCanteen domain and CQRS handlers with hand-written fakes, Given_When_Then names and Arrange-Act-Assert, and measures coverage (coverlet + ReportGenerator) to 100% of the domain and handlers. Use when adding or changing tests under tests/CampusCanteen.Domain.Tests or tests/CampusCanteen.Api.Tests, when a domain class or handler changes, or when the coverage report must be produced.
---

# unit-testing: domain and handler tests, 100% covered

Unit tests prove the **domain** and the **handlers** in isolation: no web host, no database, no real clock. Endpoints are covered by `integration-testing`, not here.

## Context (read this instead of exploring)

- **Projects:** `tests/CampusCanteen.Domain.Tests` (aggregates, value objects, `Result`, `<Aggregate>ErrorsTests`), `tests/CampusCanteen.Forecasting.Tests` (calendar, plan and series, forecasters, `ForecastErrors`, and the shared weekly/one-day `Backtest`; one class per file) and `tests/CampusCanteen.Api.Tests` (one `<Slice>HandlerTests` per handler, under `Features/` mirroring `src/`; `Common/CanteenOptionsTests` for the startup check of the pickup settings, `Common/CsvTests` for the API's CSV format; `Features/Reports/Shared/WasteTests` for the reports' leftover and waste rate (Sprint 9 item 2); `Common/Email/` for the email settings' check (SMTP and Gmail), the MIME message, `EmailText` (D63) and which SMTP failures are `Email.SendFailed` (D55, D56; outside the coverage scope, which is the domain and `Features`); `Features/Accounts/Shared/StudentSignUpOptionsTests` for R23 and R24's startup check).
- **Fakes and builders that exist** (`tests/CampusCanteen.Api.Tests/Fakes/`): `FakeMenuItemRepository` (`NextDeleteError` fails the next delete, R45), `FakeDailyMenuRepository`, `FakeOrderRepository`, `FakeStudentOrdersReader` (returns a given page, records `LastCall`), `FakeDayOrdersReader` (returns the given rows, records `LastDate`), `FakeDailyReportReader` (reports by date, `DailyMenu.NotFound` otherwise), `FakePeriodReportReader` (returns the `PeriodReport` it is given, records `LastRange`), `FakeUnitOfWork`, `MenuItemBuilder` (`Active`, `Inactive`), `DailyMenuBuilder` (`On(date, dishIds)`, 10 portions each, one 12:00–12:15 slot for 20; `Noon`), `OrderBuilder` (`Placed`, `Placed(menu, clock, lines)` for several dishes, `PlacedWithoutReservation`, `PaidFromWallet(menu, clock, wallet, lines)` reserved, booked and charged as `PlaceOrder` leaves them, D66; a line's price is `new NewOrderLine(dish, n) { UnitPrice = p }`, else 0), `FakeWalletRepository` (D66: `Wallets`, `NextUpdateError`, `UpdateCount`; the wallets are live instances, so a charge shows at once), `WalletBuilder` (`Holding(studentId, balance, clock)`, one top-up), `ScriptedPaymentProvider` (D67: answers the `Checkout` and `Event` the test gives it, keeps `Started` and `LastRead`), `FakeWalletHistoryReader` (returns a given page, a balance of 0 and no entries by default; records `LastRequest`), `FakeTakingsReader` (the given `DayTakings` inside the range asked, records `LastRange`), `FakeStudentSpendingReader` (R38: returns the `StudentSpending` it is given, as given, `StudentSpending.None` by default; records `LastRequest`, `null` when the handler never asked), `TestClockExtensions.ToCanteenClock()`, `FakeDemandSeriesSource` (the totals it is given, filtered to the range), `FakeDishDemandSource` (menu dishes filtered to the range, and the dishes; empty by default, D45), `FakeForecastLog` (keeps `Entries`), `FakeForecastLogReader` (the rows it is given, filtered to the UTC range and ordered; records `LastRange`), `FakeAccountRepository` (`NextAddError`, `NextUpdateError`; `RemoveAsync` takes the account out at once, D68), `FakeStudentAccountsReader` (D68: returns a given page, records `LastRequest`), `FakePendingRegistrationRepository` (R24: `Registrations`, `NextAddError`, `NextUpdateError`, `NextRemoveError`, `UpdateCount`), `FakePendingPasswordResetRepository` (R25: `Resets` and the same four; a missing reset is `Account.CodeWrong`), `FakeDishRatingRepository` (R31: `Ratings`, `Clear` for `OnReset`; adds take effect at once, a changed rating is the live instance), `FakeCartRepository` (D60: `Carts`, `NextAddError`, `NextUpdateError`, `Clear` for `OnReset`; removals take effect at once), `FakeNotificationRepository` (D70: `Notifications`, live instances, `Clear` for `OnReset`; `ToRemind[date]`, the students `GetStudentsToRemindAsync` answers, since the fake reads no carts or orders), `FakeNotificationsReader` (returns a given page, records `LastRequest`), `FakeWaitlistRepository` (`Entries`, `Clear`), `FakeFavouriteDishRepository` (R43: `Favourites`, `Clear`; newest first), `FakeAccountSessionRepository` (R44: `Sessions`, live instances; `Seen` records each last-seen write), `FakeAuditLogRepository` (R45: `Entries`, `Clear` for `OnReset`), `TestAudit` (`Actor`, the acting account's id every staff command gets as `ByAccountId`; `Trail()` an `AuditTrail` over a log nobody reads, `Trail(log)` and `Trail(log, clock)` for a test of what is recorded), `FakeAuditLogReader` (the rows it is given, filtered to the UTC range and ordered newest first; records `LastRange` and `LastPage`), `TestWaitlist.Notifier()` (a `WaitlistNotifier` over fakes, nobody waiting) and `Notifier(waitlists, notifications, dishes)` for the hooks' tests, `RecordingLogger<T>` (every level enabled, keeps `Messages`: a `[LoggerMessage]` body is reached only when its level is, which `NullLogger` never is), `FakeEmailSender` (`Sent`, `NextError`), `FakeVerificationCodes` (the codes given, in order, then the last again), `FakePasswordHasher` (`"hashed:" + password`, `HashCount`), `AccountBuilder` (`With(email, role, password)`, hashed for `FakePasswordHasher`, an administrator with `TotpSecret`, the RFC 6238 test key; `Deactivated(email, role)`). `Common/Auth/TotpCodesTests` checks R17's codes against the RFC's own vectors (`TestClock.AtUtc`); `Common/Auth/SignInThrottleTests` checks R30's window on `TestClock`, and the `SignIn`, `ResetPassword`, `ChangePassword` and `DeleteMyAccount` handler tests use the real `SignInThrottle` on the same clock (no fake).
- **Clock:** `tests/Shared/TestClock.cs` (`MondayMorning()` = Mon 2 Nov 2026 09:30 Bucharest, `AtLocal`, `AtUtc` for what is defined in UTC, `Advance`), linked into each test project that uses time. `CampusCanteen.Tools.Tests` tests parsers, synthetic demand and Evaluate's printed `Report` (`ReportTests`, the console captured, in the `SharedConsole` collection, never in parallel) without a clock. `Domain.Tests/Accounts/EmailedCodeTests` tests the internal `EmailedCode` directly (F7), beside the two roots that use it.
- **Global usings** (csproj): `Xunit`, `FluentAssertions`, `CampusCanteen.Testing`, `CampusCanteen.Domain.Common`, and `CampusCanteen.Api.Tests.Fakes` in `Api.Tests`.
- **Coverage today:** 100% of domain and handlers (README §11 has the numbers and the exclusion table); scope in `tests/coverage.runsettings`.
- **What to test:** the rule IDs in README §5 (each test of a rule carries its `[Trait("Rule", "Rn")]`), the codes in `<Aggregate>Errors`.
- **Don't open:** `coverage/`, `bin/`, `obj/`, `tests/CampusCanteen.Api.IntegrationTests/` (other skill).

## When to use

- A domain class or a handler is added or changed: write or update its tests in the same change.
- The coverage numbers must be checked (the report is built locally in `coverage/report/`, never committed, D46).

## Projects and packages

| Project | References | Tests |
| --- | --- | --- |
| `tests/CampusCanteen.Domain.Tests` | `CampusCanteen.Domain` | aggregates, value objects, `Result` |
| `tests/CampusCanteen.Api.Tests` | `CampusCanteen.Api`, `CampusCanteen.Domain` | handlers (`Features/**/<Slice>Handler`) |

- Versions are pinned in `Directory.Packages.props`:
  - `xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.5;
  - `Microsoft.NET.Test.Sdk` 18.11.0, `coverlet.collector` 10.1.0;
  - `FluentAssertions` **7.\*** (7.x is Apache 2.0; never 8).
- **No mocking library** (no Moq, NSubstitute, FakeItEasy).
- `tests/.editorconfig` holds test-only analyzer exceptions, each with a one-line reason. It starts with:
  `dotnet_diagnostic.CA1707.severity = none` (`# Given_<state>_When_<action>_Then_<expected> names require underscores (Sprint 2 assignment).`).
  Never relax a rule for `src/`.
- Both projects are added to `CampusCanteen.slnx`.

## Naming and layout

- Test class: `<ClassUnderTest>Tests` (`DailyMenuTests`, `PublishDailyMenuHandlerTests`).
- Test method: `Given_<state>_When_<action>_Then_<expected>`, in PascalCase words: `Given_PastDate_When_Publishing_Then_ReturnsDateInPast`.
- Files mirror production: `src/CampusCanteen.Api/Features/DailyMenus/PublishDailyMenu/PublishDailyMenuHandler.cs` → `tests/CampusCanteen.Api.Tests/Features/DailyMenus/PublishDailyMenu/PublishDailyMenuHandlerTests.cs`.
- A test of a README §5 rule carries `[Trait("Rule", "R9")]`.

## Rules for every test

1. **Arrange / Act / Assert**, separated by exactly one blank line; no `// Arrange` comments needed.
2. **One behaviour per test.** Several assertions are fine when they describe that one behaviour.
3. **No logic in tests:** no `if`, `switch`, loops or `try`. Input variants use `[Theory]` with `[InlineData]` or `[MemberData]`.
4. **Hand-written fakes** in `tests/CampusCanteen.Api.Tests/Fakes/`:
   - `FakeMenuItemRepository`, `FakeDailyMenuRepository`, `FakeOrderRepository`: in-memory lists that honour the interface's error contract;
   - `MenuItemBuilder`, `DailyMenuBuilder`, `OrderBuilder`: valid data through the real domain factories (`OrderBuilder.Placed` also reserves and books on the menu, as `PlaceOrder` leaves it);
   - `FakeUnitOfWork`: counts saves and resets; `NextSaveError` fails the next save, `FailNextSaves(error, times)` several; `OnReset` runs on `Reset()`, so a retry test can drop what the failed attempt left in the fakes (`unitOfWork.OnReset = orders.Clear`), as EF Core's change tracker would. When the failed attempt **changed** live objects (an order and its menu, `UpdateOrder`), `OnReset` puts them back through the domain as stored, or the retry sees the change already made and the test proves nothing;
   - `TestClock : TimeProvider`: a settable UTC now (`AtLocal`, `MondayMorning()`) and `Advance(TimeSpan)`. **One shared file for every test project that needs a clock**, `tests/Shared/TestClock.cs` (namespace `CampusCanteen.Testing`, BCL only), linked in with `<Compile Include="..\Shared\TestClock.cs" Link="TestClock.cs" />` and `<Using Include="CampusCanteen.Testing" />`. Never a copy per project: two copies drift apart;
   - `TestCanteenOptions` (`Fakes/TestCanteenOptions.cs`): `Default` (the `CanteenOptions` defaults, R29's share 20 %) and `WithShare(percent)`, for the handlers that inject `IOptions<CanteenOptions>` (`PlaceOrder`, `UpdateOrder`, `SaveCart` and every menu answer); `DailyMenuBuilder`'s 10 portions allow 2 per order, so a stock test makes the menu short first (`menu.ReservePortions(dish, 9)`) instead of asking 11;
   - `CanteenClock` built with the `ToCanteenClock()` extension in `Fakes/TestClockExtensions.cs` (`new(clock, Options.Create(new CanteenOptions()))`). It stays in `Api.Tests`, so the shared `TestClock` references nothing from `src/`;
   - **a write that can fail after a read of the same row gets a `Next<Write>Error` hook** (`FakeMenuItemRepository.NextDeleteError`): once `DeleteMenuItem` read the dish first, for the audit log's label (R45), the fake's own not-found on delete could no longer happen and the handler's failure branch dropped out of the 100 %; the hook stands for the dish deleted between the read and the write;
   - a read interface (`I<Name>Reader`) gets a `Fake<Name>Reader` that returns the rows the test gives it, so a query handler test checks mapping, filters and paging without a database.
5. **Never the real clock:** no `DateTime.Now`, `TimeProvider.System` or `DateTime.Today`. Dates are fixed: `TestClock.AtLocal(2026, 11, 2, 9, 30)` (a Monday, 09:30 Bucharest).
6. **No dependence on order or shared state:** each test builds its own fakes. No static mutable fields, no class fixtures that hold state.
7. **Assert behaviour, not implementation:**
   - assert the `Result` (success, `Error.Code`), returned data, and fake repository contents or save count;
   - never assert private state through reflection, and never which private method ran;
   - internal domain methods are covered through the aggregate root's public methods. **One exception:** a guard clause that the root makes unreachable (for example `ChangeTotal` throwing when `CanChangeTotal` would refuse) is tested directly. `CampusCanteen.Domain.csproj` declares `<InternalsVisibleTo Include="CampusCanteen.Domain.Tests" />` for that, and nothing else uses it.
8. Error assertions use the code: `result.Error.Code.Should().Be("DailyMenu.DateInPast")`.
9. **Stand on the boundary and mix the list** (D71, Stryker.NET): a limit is tested **at** the limit on the allowed side (a total equal to what is reserved, an email of exactly the maximum) as well as one past it, and a rule over a list gets a list with the bad item **among good ones**, since `Any` → `All` cannot be seen with a list of one. Mutation testing (README §11, run from a test project's folder) found both kinds of gap behind 100 % coverage.

## Coverage: 100% of the domain and the handlers

- **Collect:** `dotnet test --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory coverage/raw`.
- **`tests/coverage.runsettings`** (coverlet) selects the domain and the handlers by including whole namespaces, then excluding what is not a handler:
  - `<Include>[CampusCanteen.Domain]*,[CampusCanteen.Api]CampusCanteen.Api.Features.*</Include>`;
  - `<Exclude>[CampusCanteen.Api]*Endpoint*,[CampusCanteen.Api]*Request*,[CampusCanteen.Api]*Response*,[CampusCanteen.Api]*Command,[CampusCanteen.Api]*Query,[CampusCanteen.Api]*Handlers</Exclude>`;
  - **Never select handlers with a type pattern such as `...Features.*Handler`.** Combined with other filters, it made coverlet drop the whole Api assembly, and the report silently measured no handler at all. An async method's code also lives in a nested state-machine type (`CreateMenuItemHandler/<HandleAsync>d__1`), which an end-anchored pattern misses.
  - After every run, check that the report lists **both** assemblies and every `*Handler` class (68 today) and `CampusCanteen.Forecasting` before trusting the percentages.
- **Report:** ReportGenerator, as a local tool in `.config/dotnet-tools.json` (`dotnet-reportgenerator-globaltool` 5.6.1, D50):
  `dotnet tool restore` then `dotnet reportgenerator -reports:"coverage/raw/**/coverage.cobertura.xml" -targetdir:coverage/report -reporttypes:"Html;TextSummary"`.
  The whole `coverage/` folder is gitignored (D46): never commit the report. CI builds its own and uploads it as `coverage-report`.
- **Target:** 100% **line and branch** coverage of every included class. A missed branch means a missing test, not an exclusion.
- **Exclusions:** only what cannot be unit-tested, each listed in README §11's exclusion table with a one-line reason. The table starts with `Program.cs` (host wiring, covered by integration tests) and EF Core generated code.
  - A constructor that only EF Core calls (by reflection, marked `// For EF Core materialisation only.`) gets `[ExcludeFromCodeCoverage(Justification = "...")]` and a row in that table. It is exercised by the integration tests.
  - No `[ExcludeFromCodeCoverage]` on anything a test can reach. Error factories used only by repositories (`DuplicateId`) are reachable: test them in an `<Aggregate>ErrorsTests` class.
- README §17 keeps the 5 lines: run the tests, get the coverage report.

## Example

```csharp
namespace CampusCanteen.Domain.Tests.DailyMenus;

public class DailyMenuTests
{
    private static readonly DateOnly Today = new(2026, 11, 2);

    [Fact]
    [Trait("Rule", "R9")]
    public void Given_PastDate_When_Publishing_Then_ReturnsDateInPast()
    {
        var yesterday = Today.AddDays(-1);

        var result = DailyMenu.Publish(yesterday, [ValidEntry()], [ValidSlot()], Today);

        result.Error.Code.Should().Be("DailyMenu.DateInPast");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Given_PortionsNotAboveZero_When_Publishing_Then_ReturnsInvalidPortions(int portions)
    {
        var entry = new NewMenuEntry(Guid.CreateVersion7(), portions);

        var result = DailyMenu.Publish(Today, [entry], [ValidSlot()], Today);

        result.Error.Code.Should().Be("DailyMenu.InvalidPortions");
    }

    private static NewMenuEntry ValidEntry() => new(Guid.CreateVersion7(), 10);

    private static NewPickupSlot ValidSlot() => new(new TimeOnly(12, 0), new TimeOnly(12, 15), 20);
}
```

```csharp
namespace CampusCanteen.Api.Tests.Features.MenuItems.DeleteMenuItem;

public class DeleteMenuItemHandlerTests
{
    [Fact]
    [Trait("Rule", "R13")]
    public async Task Given_DishOnAMenu_When_Deleting_Then_ReturnsInUseAndSavesNothing()
    {
        var dish = MenuItemBuilder.Active("Tomato soup");
        var menuItems = new FakeMenuItemRepository(dish);
        var dailyMenus = new FakeDailyMenuRepository(DailyMenuBuilder.With(dish.Id));
        var unitOfWork = new FakeUnitOfWork();
        var handler = new DeleteMenuItemHandler(menuItems, dailyMenus, unitOfWork);

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(dish.Id), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.InUse");
        menuItems.Items.Should().ContainSingle();
        unitOfWork.SaveCount.Should().Be(0);
    }
}
```

## Done when

- [ ] `dotnet test` passes, and every test name matches `Given_*_When_*_Then_*`.
- [ ] The coverage summary shows 100% line and branch for the domain and handlers.
- [ ] The report was built and read (100 %, both assemblies and every handler listed), README §11's numbers and exclusion table are current, and nothing under `coverage/` is staged.
- [ ] No test uses a mocking library, the real clock, `if`, a loop, or shared state.
- [ ] If the change made anything in *Context* untrue (a new fake, builder or test project), *Context* is updated in the same change.
- [ ] If the run went wrong somewhere (wrong output, a missing rule), the skill is fixed too and the skill log (`docs/prompts/`, the sprint's file) says what changed and why (D26).
