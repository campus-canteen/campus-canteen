---
name: integration-testing
description: Writes CampusCanteen integration tests that call the real API over HTTP through WebApplicationFactory<Program> on an in-memory SQLite database (one open connection and a fresh database per test), and assert status code, response body and database state. Use when an endpoint or slice is added or changed, when persistence changes, or when tests under tests/CampusCanteen.Api.IntegrationTests are created or updated.
---

# integration-testing: real HTTP on in-memory SQLite

Integration tests prove that a slice works **end to end**: routing, binding, handler, domain, EF Core, the error mapping. They are the tests that cover the endpoints.

## Context (read this instead of exploring)

- **Project:** `tests/CampusCanteen.Api.IntegrationTests`, one `<Slice>EndpointTests` per slice under `Features/` mirroring `src/`.
- **Host:** `Infrastructure/CanteenApiFactoryBase.cs` holds what every host shares (`Testing` environment, the `DbContext` and `TimeProvider` swaps, `Clock`, `InDatabaseAsync`, and email (D53): `Email:Mode` `PickupFolder` into `MailDirectory`, a folder of the factory's own that it deletes, read with `LatestCodeFor(email)`; `Security:RequireHttps=false`, since the test server speaks plain HTTP (D69); `new CanteenApiFactory((WebHostDefaults.EnvironmentKey, "Production"), CanteenApiFactory.HttpsAsDeployed)` is a host as deployed, with the redirect, HSTS and a `Secure` cookie (`Common/HttpsTests`: a client with `BaseAddress` `https://canteen.example`, since HSTS skips `localhost`, `AllowAutoRedirect` and `HandleCookies` off; a request from a given address is `factory.Server.SendAsync(context => context.Connection.RemoteIpAddress = ...)`, the forwarded-headers case); `new CanteenApiFactory((WebHostDefaults.EnvironmentKey, "Development"))` maps the development route, and `("Email:Mode", "Smtp")` with a closed port reaches `Email.SendFailed`; `TestSmtpServer` (D55, the `SmtpServer` package) is a real SMTP server on a free localhost port: `Accepting()` keeps `Messages` as MimeKit messages, `RefusingSignIn()`, `Silent()` never answers, and `new CanteenApiFactory(smtp.Settings(timeoutSeconds))` sends the API's mail through it; `TestStripeApi` (D67) answers for Stripe's checkout sessions the same way, through Stripe's real library, and `StripeEvents` writes and signs its events (`Settings()`, `Completed(studentId, change:)`, `Sign(payload, at)`, `client.PostStripeEventAsync`); `TestGmailApi` (D56) answers for Google's token and send endpoints on a free localhost port (Kestrel in the test process): `Accepting()` keeps `TokenRequests` (the forms) and `Sent` (each message decoded from `raw`, with its `Authorization`), `RefusingTheToken()` (`invalid_grant`), `FailingTheSend()` (500), `RefusingTheFirstSendAsUnauthorised()` (401 once), `Silent()`; `await using`, and `gmail.Settings(timeoutSeconds)` for the factory); a derived factory overrides only `ConfigureDatabase(DbContextOptionsBuilder)` and, when it needs to, `ConfigureWebHost` (calling `base` first). Never repeat the base's code in a new factory. `Infrastructure/CanteenApiFactory.cs` exists: fresh in-memory SQLite per factory, optional app settings (`new CanteenApiFactory(("Canteen:OrdersPageSize", "2"))`), `Clock` (the shared `TestClock`, Mon 2 Nov 2026 09:30 Bucharest; move it with `_factory.Clock.Advance`), `InDatabaseAsync(db => ...)` for a fresh `DbContext` scope. `Infrastructure/TestLogger<T>` keeps every message an adapter logged, formatted (`Messages`), for a test of what it says.
- **Helpers that exist** (`Infrastructure/`): `ApiClientExtensions` (`MenuItems`, `DailyMenus`, `Orders` routes; `CreateMenuItemAsync`, `PublishMenuAsync`, `PublishRequest`, `Noon(capacity)`, `OrderRequest`, `PlaceOrderAsync`, `UpdateOrderAsync(orderId, pickupStart, (dishId, quantity)...)`, `CancelOrderAsync`, `MarkPickedUpAsync`, `MarkNoShowAsync`, `MyOrders`, `DailyReport(date)`, `PeriodReport(from, to)`; D42: `RegisterCode`, `RegisterVerify` (D53; the old `Register` route is retired), `SignIn`, `SignOut`, `Me` routes; D60: `Cart`, `CartOn(date)`, `SaveCartAsync(date, pickupStart, (dishId, quantity)...)`, `GetCartAsync(date)`; `SignInAsync(email, password, code)`, `AccountIdAsync()`; R18: `Staff`, `StaffAccount(id)`; D58: `StaffPassword(id)`, `MyPassword`; R25: `PasswordResetCode`, `PasswordReset`) and `ProblemDetailsExtensions` (`ReadProblemCodeAsync`, `ReadProblemCodeOrNullAsync` for a response that may be a success). **Role clients (B2):** every route but the open ones needs a signed-in role, so tests act through `await _factory.CreateClientAsAsync(AccountRole.Manager | CounterStaff | Administrator)` or `CreateStudentAsync()`: each call puts a new account straight in the database (one password hash per test run; `AddAccountAsync(email, role)` does only that, for an account a test signs in itself; `_factory.RegisterStudentAsync(client, email, name, password)` signs a student up through routes 32 and 33 with the code from the factory's mail folder, `LatestCodeFor(email)`, D53) and signs a new client in through the real route (an administrator with `TestTotpSecret` and `CurrentCode()`, the code at `Clock`'s time, R17); two student clients are two students (R11), and the factory disposes them. A test class signs in in `InitializeAsync` (`IAsyncLifetime`) and stays `IDisposable` for the factory (CA1001). Moving `Clock` more than 14 days ahead expires the sign-in (the cookie reads the same clock): sign in again after the jump. A second session of one account (R26: a password change ends the others) is `_factory.CreateClient()` signed in with `SignInAsync(email, CanteenApiFactoryBase.TestPassword)`. **No machine's credentials (D69, F8):** the base factory sets `DevAccounts:File` to empty, so no `.dev-accounts.json` is read, also by a factory running as Development; a test that needs the file (`SeedAccountsStartupTests`) writes its own, named with a leading dot as the real one is, and points `DevAccounts:File` at it. **Sign-in:** the factory's client keeps cookies, so `SignInAsync` signs that client in for its next requests; to read the `Set-Cookie` header itself, use `CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false })`. Seeded accounts come from settings: `new CanteenApiFactory(("Accounts:Seed:0:Email", ...), ...)`; the `Testing` environment has none.
- **Global usings** (csproj): `System.Net`, `System.Net.Http.Json`, `Xunit`, `FluentAssertions`, `Microsoft.EntityFrameworkCore`, `CampusCanteen.Testing`, the `Infrastructure` and `Persistence` namespaces.
- **The share of a dish (R29, D61):** the host runs with the default 20 %, so one order holds at most 2 of a menu's 10 portions (`PublishMenuAsync`). A test about stock (R4) or the demand turned away (R19) that needs more takes `new CanteenApiFactory(CanteenApiFactory.WholeDishShare)` (100 %, in the test, or for a class whose tests all need it: the reports and the forecast) **and** lets another order take portions first: even at 100 % an order may not hold more than the dish's total, so *11 of 10* is `Order.TooManyPortions`, never `DailyMenu.SoldOut`.
- **The sign-in limit (R30, D62):** the throttle is a singleton of the factory, in memory, so each factory starts with no counts. TestServer gives no client address, so all of a factory's clients share one address count (50 by default): a test that fails sign-ins on purpose stays under it, or sets its own number (`new CanteenApiFactory(("Canteen:SignInFailuresPerAddress", "3"))`). `Retry-After` is `response.Headers.RetryAfter.Delta`; `_factory.Clock.Advance` ends a lock.
- **Parallel requests:** `Infrastructure/ParallelCanteenApiFactory.cs` (`OnTemporaryFile()`, `OnSharedCacheMemory()`): one connection per `DbContext` to one database, warnings-only logging. `CanteenApiFactory`'s single connection cannot serve two requests at once.
- **Routes and codes:** README §7; rules README §5. Today 1027 tests (Sprint 9 item 5, R44, D78, added `Features/Sessions/SessionsEndpointTests` (two devices signed in with their own `User-Agent` through `TryAddWithoutValidation`; one pins the raw JSON, rule 9; a copy of a cookie kept by a client with `HandleCookies = false` is refused once its session ended; `_factory.Clock.Advance` past an hour, then past 14 days, shows the hourly last-seen write keeping a session alive) and `Persistence/EfAccountSessionRepositoryTests`, routes 64 to 66 in `ApiClientExtensions` as `MySessions` and in the route matrix, whose `StoredRowsAsync` leaves out the sessions, since every signed-in client of a test makes one; Sprint 9 item 1, R43, added `Features/Favourites/FavouritesEndpointTests` (one pins the raw JSON, rule 9) and `Persistence/EfFavouriteDishRepositoryTests`, routes 61 to 63 in `ApiClientExtensions` as `MyFavourites` and in the route matrix, whose `StoredRowsAsync` counts `FavouriteDishes` too; Sprint 9's item 2 added `Features/Reports/ReportWasteEndpointTests` (routes 17 and 30's waste, and its raw JSON) and a test in `EfDailyReportReaderTests` of the no-show value at the prices the orders were placed at, after the dish's price changed; Sprint 8's item 10, R38, added `Features/Orders/GetMySpending/GetMySpendingEndpointTests` (one of its tests pins the raw JSON, rule 9) and `Persistence/EfStudentSpendingReaderTests`, route 55 in `ApiClientExtensions` as `MySpending` and `MySpendingFor(from, to)` and in the route matrix, `PlaceOrderAsync(date, payment, (dishId, quantity)...)` for an order of several dishes, and `_factory.DeleteDishesAsync(dishIds)`, which deletes every menu and then those dishes straight in the database: an order line whose dish is gone, which the API cannot produce (R13, R14); N5, D70, added `Features/Notifications/RunNotificationsTests` (the background service's handler resolved from `_factory.Services` in its own scope, the emails read as files in `MailDirectory`) and `Common/Notifications/NotificationDispatcherTests` (the service itself: arranged with it off, then `ParallelCanteenApiFactory.OnTemporaryFile().WithWebHostBuilder` switches it on with a 1 s tick and the test polls the row with a `Stopwatch`; its timer runs in real time); the base factory sets `Notifications:DispatcherEnabled` to `false`, so no run happens behind a test; N4, D70, added `Features/Notifications/NotificationsEndpointTests`, `Features/Waitlists/WaitlistEndpointTests` (a one-portion menu sold out by a first student; a cancel and a larger portion count tell the waiting one), `Persistence/EfNotificationRepositoryTests`, `EfNotificationsReaderTests`, `EfWaitlistRepositoryTests`, routes 56 to 60 in `ApiClientExtensions` as `MyNotifications`, `MyNotificationsRead`, `MyWaitlist`, and in the route matrix, whose `StoredRowsAsync` counts notifications and waitlist entries too; F8, D69, added 3 in `SeedAccountsStartupTests`; P1, D68, added `Features/Accounts/{Profile,GetMyData,DeleteMyAccount,StudentAccounts}` and `Persistence/EfStudentAccountsReaderTests`, routes 49 to 54 in `ApiClientExtensions` as `MyProfile`, `MyData`, `MeRoot` (the `DELETE` with a body, sent through `HttpRequestMessage` with `JsonContent`), `Students` and `StudentAccount(id)`; W4, D67, added `Common/Payments/`, `Features/Wallets/{StartCardTopUp,ConfirmCardTopUp}` with `CardTopUpLoadTests`, whose `ParallelCanteenApiFactory` takes settings through `WithWebHostBuilder`, and `DevCheckoutEndpointsTests`; W1 added `Persistence/EfWalletRepositoryTests`, `Features/Orders/OrderPaymentEndpointTests` and `WalletLoadTests`; W2 added `Features/Wallets/{GetMyWallet,TopUpWallet,PayOutWallet}`, `Features/Reports/ReportTakingsEndpointTests` and `Persistence/EfWalletHistoryReaderTests` and `EfTakingsReaderTests`; a wallet gets money through `_factory.FundWalletAsync(studentId, amount)`, straight in the database, so an order's test needs no counter client (the counter's route is `ApiClientExtensions.TopUps`, with `MyWallet` and `Payouts`; `PlaceOrderAsync(date, dish, "Wallet")` pays from it), and is read with `_factory.BalanceAsync(studentId)`; a wallet's entries made at one test-clock instant have no fixed order, so advance the clock between them when a test reads the history): `Features/Auth/RouteAuthorization/RouteAuthorizationTests` proves R16 on every route × every role (401 without a cookie, 403 for a role the route is not for, the slice reached for the roles it is for, open routes open: 288 cases; a new route gets its row there; its `StoredRowsAsync` counts pending sign-ups, password resets and wallets too); the rest cover all 63 slices and the Development-only route, the SMTP adapter against `TestSmtpServer` and the Gmail adapter against `TestGmailApi` (the forecast also with `Ai:Provider = MlNet`, so CI proves ML.NET loads), 4 deterministic concurrency tests (`Persistence/`: last portion, last slot place, the retry seeing `SoldOut`, cancel against pickup of one order), the model-drift guard (`Persistence/ModelMatchesMigrationsTests`, F5: the API's model has no change its migrations lack; run it after any change to an entity, since only M1 runs `dotnet ef`), the report readers' own tests (`Persistence/Ef<Name>ReaderTests`, F4: arranged through the API, then the reader called directly with `_factory.ReadAsync(db => new Ef<Name>Reader(db).GetAsync(...))`, which returns the result and the SQL commands sent (`CountedReads`), so each test pins the reader's round trips too), 40 load-test runs (§9.3) and 10 of the wallet's (`WalletLoadTests`: ten orders of one student on ten days racing for money for three, D66), each adapter's and repository's own class (F7: `Common/Email/GmailApiEmailSenderTests`, with a scripted `HttpMessageHandler` beside `TestGmailApi` for answers that server does not give, `SmtpEmailSenderTests`, `PickupFolderMailboxTests`; `Persistence/Ef<Aggregate>RepositoryTests` for menu items, daily menus, carts, accounts and orders, each repository built on `InDatabaseAsync`'s `DbContext` and saved with `db.SaveChangesAsync()` or `new EfUnitOfWork(db)` where the conflict mapping matters), and `Features/Carts/SaveCart/SaveCartLoadTests` (10 runs: two first saves of one cart at once both answer 204 and leave one cart, D60), and `Features/Orders/RateOrderDishes/RateOrderDishesLoadTests` (10 runs: a double tap's two first ratings of one dish both answer 204 and leave one rating, R31). `ApiClientExtensions` also has `Ratings(orderId)` and `RateAsync(orderId, (dishId, liked)...)` (route 42).
- **Don't open:** `coverage/`, `bin/`, `obj/`, `tests/CampusCanteen.Api.Tests/` (other skill).

## When to use

- A slice or endpoint is added or changed: add or update its tests in the same change.
- Persistence changes (mapping, index, unit of work).

Run after `efcore-sqlite-repositories` (the API must run on EF Core + SQLite).

## Project and packages

- `tests/CampusCanteen.Api.IntegrationTests`, referencing `CampusCanteen.Api` and `CampusCanteen.Infrastructure`, added to `CampusCanteen.slnx`.
- Packages: `Microsoft.AspNetCore.Mvc.Testing` **11.0.0** (same patch as EF Core), plus the unit-testing set (`xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `coverlet.collector`, `FluentAssertions` 7.\*). No mocking library.
- `tests/.editorconfig` already allows the `Given_When_Then` underscores (CA1707).

## The test host: `CanteenApiFactory`

`tests/CampusCanteen.Api.IntegrationTests/Infrastructure/CanteenApiFactory.cs`: derives from `CanteenApiFactoryBase` (`WebApplicationFactory<Program>`), `IDisposable`.

1. Creates `new SqliteConnection("DataSource=:memory:")` and **opens it in its constructor**. The connection stays open for the factory's lifetime: an in-memory SQLite database lives only while one connection to it is open.
2. `ConfigureDatabase(options) => options.UseCanteenSqlite(_connection)` (the app's SQLite setup, D29). The base's `ConfigureWebHost` does the rest, and `CanteenApiFactory` adds only its app settings after calling it:
   - `UseEnvironment("Testing")`;
   - remove the app's `DbContextOptions<CampusCanteenDbContext>` registration and add it back through `ConfigureDatabase`;
   - replace `TimeProvider` with the **shared** `TestClock` (`tests/Shared/TestClock.cs`, linked into the project as the `unit-testing` skill describes; never a second copy in `Infrastructure/`) fixed at **Monday 2 Nov 2026, 09:30 Europe/Bucharest**, so "today", the cutoff and past/future dates are deterministic.
3. The database is created by the app's own `MigrateDatabase()` at startup (the migrations, D23), never by `EnsureCreated` in a test.
4. `Dispose` disposes the factory, then the connection.

**A fresh database per test:** every test class takes no fixture. It creates its own factory in its constructor (`IDisposable`), and xUnit creates a new instance per test, so every test gets a new connection and an empty database. No `IClassFixture`, no `ICollectionFixture`, no static state.

## Naming and layout

- Class: `<Slice>EndpointTests`, in a folder mirroring the slice: `tests/CampusCanteen.Api.IntegrationTests/Features/DailyMenus/PublishDailyMenu/PublishDailyMenuEndpointTests.cs`.
- Method: `Given_<state>_When_<action>_Then_<expected>`, the same as unit tests; `[Trait("Rule", "R9")]` when a §5 rule is tested.
- Arrange / Act / Assert separated by a blank line; no `if`, loops or `try` in a test.

## Rules for every test

1. **Real HTTP:** `factory.CreateClient()` and `PostAsJsonAsync` / `GetAsync` / `PutAsJsonAsync` / `DeleteAsync` on the **`/api/v1/...`** routes. Never call a handler or repository directly to act.
2. **Arrange through the API** when there is an endpoint for it (create the dish, publish the menu, place an order to reserve stock). Seed through the `DbContext` only for states the API refuses or cannot produce.
3. **Assert three things, every time:**
   - the **status code**;
   - the **body**: the slice's response type via `ReadFromJsonAsync<…>()`, or for an error, the `ProblemDetails` and its `code`;
   - the **database state**: `_factory.InDatabaseAsync(db => ...)` with `AsNoTracking()`. A rejected request must leave the database unchanged. For a **query**, the check is that the body matches what the database holds (counts, totals), and that the query changed nothing.
4. **Coverage per slice:** at least one happy path and one failure for **every** slice (how many there are is in *Context*, never repeated here). Failures prefer domain codes (`DailyMenu.AlreadyPublished`, `MenuItem.InUse`) over framework ones.
5. Tests are independent and pass in any order, alone or together.
7. **Parallel requests** (the hard rule, §9.3) use `ParallelCanteenApiFactory`, fire the requests with `Task.WhenAll`, and assert what is guaranteed whatever the interleaving (nothing oversold, every 201 matched by its rows, every refusal a 409), never one exact interleaving. Repeat them with `[MemberData]` runs, on a file database and on shared-cache memory.
6. **Queries:** an empty range returns `200` with an empty list; paging is tested with more rows than one page (the second page continues the first, no overlap); a bad filter (`from` after `to`) is a `400` with its code. **Assert an order only where the slice promises one** (pickup start, name, menu date): rows ordered by a v7 id are in creation order only across milliseconds, and the lines of one order are created in the same one, so compare them with `BeEquivalentTo`, never `Equal` (a test that did failed about half its runs, C1).
8. **Each adapter and repository has its own test class** (F7, the teacher's MIN-01), named after it (`<Class>Tests`), in the folder mirroring `src/` (`Persistence/`, `Common/Email/`): every public method, its not-found and failure answers (a clash on a unique index or a stale `Version` as `Concurrency.Conflict` through `EfUnitOfWork`; an outside service's refusals, odd answers, network failure and timeout as `Email.SendFailed`), UTC read back as UTC, and time on `TestClock`, never the system's. Endpoint tests that pass through it do not count: the coverage gate is the domain and the handlers only, so nothing else measures it. A new repository, reader or adapter gets its class in the same change; a branch a test cannot reach reliably (a race between two timeouts, a catch the library itself makes unreachable) is named in the PR.
9. **A new response gets one test of its raw JSON** (Sprint 8 item 10, `GetMySpendingEndpointTests`): the test and the API share the response record, so `ReadFromJsonAsync<…>()` still passes when a property is renamed, and only the web UI and Postman would notice. Parse the body with `JsonElement.Parse` and pin the property names of the answer and of each nested object in order (`json.EnumerateObject().Select(property => property.Name).Should().Equal("from", "to", …)`), the text of a formatted value (a month as `2026-11`, a date), that money is a JSON number (`GetDecimal()`, never its text: `12.5` and `12.50` are the same amount), and a value that may be missing as `null` rather than left out (`ValueKind.Should().Be(JsonValueKind.Null)`). Every other test of the slice reads the typed response.

## Helpers (keep them small)

- `tests/.../Infrastructure/ApiClientExtensions.cs`, request shortcuts that return the parsed response:
  - `CreateMenuItemAsync(client, name)`;
  - `PublishMenuAsync(client, date, dishId)`;
  - `PlaceOrderAsync(studentClient, date, dishId)`: one portion in the 12:00 slot for the student the client is signed in as, also the way to arrange reserved stock or a booked slot.
- `tests/.../Infrastructure/ProblemDetailsExtensions.cs`: `ReadProblemCodeAsync(response)` reads `code`.

## Example

```csharp
namespace CampusCanteen.Api.IntegrationTests.Features.DailyMenus.PublishDailyMenu;

public sealed class PublishDailyMenuEndpointTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public PublishDailyMenuEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_MenuAlreadyPublishedForDate_When_PublishingAgain_Then_Returns409AndKeepsOneMenu()
    {
        var dish = await _client.CreateMenuItemAsync("Tomato soup");
        await _client.PublishMenuAsync(new DateOnly(2026, 11, 3), dish.Id);

        var response = await _client.PostAsJsonAsync("/api/v1/daily-menus", PublishRequest(new DateOnly(2026, 11, 3), dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.AlreadyPublished");
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        (await db.DailyMenus.AsNoTracking().CountAsync(m => m.Date == new DateOnly(2026, 11, 3))).Should().Be(1);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
```

## Done when

- [ ] `dotnet test` passes, and the integration tests also pass when run alone, twice in a row.
- [ ] Every slice has at least one happy-path and one failure test.
- [ ] Every test asserts status, body and database state.
- [ ] No fixture shares a database between tests.
- [ ] If the change made anything in *Context* untrue (a new helper, route or slice count), *Context* is updated in the same change.
- [ ] If the run went wrong somewhere (wrong output, a missing rule), the skill is fixed too and the skill log (`docs/prompts/`, the sprint's file) says what changed and why (D26).
