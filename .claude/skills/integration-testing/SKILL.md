---
name: integration-testing
description: Writes CampusCanteen integration tests that call the real API over HTTP through WebApplicationFactory<Program> on an in-memory SQLite database (one open connection and a fresh database per test), and assert status code, response body and database state. Use when an endpoint or slice is added or changed, when persistence changes, or when tests under tests/CampusCanteen.Api.IntegrationTests are created or updated.
---

# integration-testing: real HTTP on in-memory SQLite

Integration tests prove that a slice works **end to end**: routing, binding, handler, domain, EF Core, the error mapping. They are the tests that cover the endpoints.

## When to use

- A slice or endpoint is added or changed: add or update its tests in the same change.
- Persistence changes (mapping, index, unit of work).

Run after `efcore-sqlite-repositories` (the API must run on EF Core + SQLite).

## Project and packages

- `tests/CampusCanteen.Api.IntegrationTests`, referencing `CampusCanteen.Api` and `CampusCanteen.Infrastructure`, added to `CampusCanteen.slnx`.
- Packages: `Microsoft.AspNetCore.Mvc.Testing` **10.0.12** (same patch as EF Core), plus the unit-testing set (`xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `coverlet.collector`, `FluentAssertions` 7.\*). No mocking library.
- `tests/.editorconfig` already allows the `Given_When_Then` underscores (CA1707).

## The test host: `CanteenApiFactory`

`tests/CampusCanteen.Api.IntegrationTests/Infrastructure/CanteenApiFactory.cs`: `WebApplicationFactory<Program>`, `IDisposable`.

1. Creates `new SqliteConnection("DataSource=:memory:")` and **opens it in its constructor**. The connection stays open for the factory's lifetime: an in-memory SQLite database lives only while one connection to it is open.
2. In `ConfigureWebHost`:
   - `UseEnvironment("Testing")`;
   - remove the app's `DbContextOptions<CampusCanteenDbContext>` registration;
   - `AddDbContext<CampusCanteenDbContext>(o => o.UseSqlite(_connection))`;
   - replace `TimeProvider` with the **shared** `TestClock` (`tests/Shared/TestClock.cs`, linked into the project as the `unit-testing` skill describes; never a second copy in `Infrastructure/`) fixed at **Monday 2 Nov 2026, 09:30 Europe/Bucharest**, so "today", the cutoff and past/future dates are deterministic.
3. The database is created by the app's own `EnsureDatabaseCreated()` at startup.
4. `Dispose` disposes the factory, then the connection.

**A fresh database per test:** every test class takes no fixture. It creates its own factory in its constructor (`IDisposable`), and xUnit creates a new instance per test, so every test gets a new connection and an empty database. No `IClassFixture`, no `ICollectionFixture`, no static state.

## Naming and layout

- Class: `<Slice>EndpointTests`, in a folder mirroring the slice: `tests/CampusCanteen.Api.IntegrationTests/Features/DailyMenus/PublishDailyMenu/PublishDailyMenuEndpointTests.cs`.
- Method: `Given_<state>_When_<action>_Then_<expected>`, the same as unit tests; `[Trait("Rule", "R9")]` when a §5 rule is tested.
- Arrange / Act / Assert separated by a blank line; no `if`, loops or `try` in a test.

## Rules for every test

1. **Real HTTP:** `factory.CreateClient()` and `PostAsJsonAsync` / `GetAsync` / `PutAsJsonAsync` / `DeleteAsync` on the **`/api/v1/...`** routes. Never call a handler or repository directly to act.
2. **Arrange through the API** when there is an endpoint for it (create the dish, publish the menu). Seed through the `DbContext` only for states the API cannot produce.
3. **Assert three things, every time:**
   - the **status code**;
   - the **body**: the slice's response type via `ReadFromJsonAsync<…>()`, or for an error, the `ProblemDetails` and its `code`;
   - the **database state**: open a scope (`factory.Services.CreateScope()`), get the `CampusCanteenDbContext`, and query with `AsNoTracking()`. A rejected request must leave the database unchanged.
4. **Coverage per slice:** at least one happy path and one failure for **every** slice (15 slices: 5 MenuItems, 6 DailyMenus, 4 Orders). Failures prefer domain codes (`DailyMenu.AlreadyPublished`, `MenuItem.InUse`) over framework ones.
5. Tests are independent and pass in any order, alone or together.

## Helpers (keep them small)

- `tests/.../Infrastructure/ApiClientExtensions.cs`, request shortcuts that return the parsed response:
  - `CreateMenuItemAsync(client, name)`;
  - `PublishMenuAsync(client, date, dishId)`;
  - `PlaceOrderAsync(client, studentId, date, dishId)`: one portion in the 12:00 slot, also the way to arrange reserved stock or a booked slot.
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
- [ ] Every one of the 15 slices has at least one happy-path and one failure test.
- [ ] Every test asserts status, body and database state.
- [ ] No fixture shares a database between tests.
- [ ] A `PROMPTS.md` entry for the run (Sprint 2).
