using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.DailyMenus.UpdateDailyMenu;

public sealed class UpdateDailyMenuEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_FutureMenu_When_ChangingTheTotalAndAddingADish_Then_Returns200KeepsTheEntryIdAndStoresBoth()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        var menu = await _manager.PublishMenuAsync(Tomorrow, soup.Id);
        var request = new UpdateDailyMenuRequest([new MenuEntryRequest(soup.Id, 25), new MenuEntryRequest(pasta.Id, 8)], [ApiClientExtensions.Noon()]);

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.DailyMenus}/{menu.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UpdateDailyMenuResponse>();
        body!.Entries.Should().HaveCount(2);
        body.Entries.Single(e => e.MenuItemId == soup.Id).Id.Should().Be(menu.Entries[0].Id);
        var stored = await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().OrderBy(e => e.PortionsTotal).ToListAsync());
        stored.Select(e => (e.MenuItemId, e.PortionsTotal)).Should().Equal((pasta.Id, 8), (soup.Id, 25));
    }

    [Fact]
    [Trait("Rule", "R14")]
    public async Task Given_TodaysMenuAfterTheCutoff_When_Updating_Then_Returns422LockedAndStoresNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var menu = await _manager.PublishMenuAsync(Today, soup.Id);
        _factory.Clock.Advance(TimeSpan.FromMinutes(30));
        var request = new UpdateDailyMenuRequest([new MenuEntryRequest(soup.Id, 99)], [ApiClientExtensions.Noon()]);

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.DailyMenus}/{menu.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.Locked");
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().SingleAsync())).PortionsTotal.Should().Be(10);
    }

    [Fact]
    [Trait("Rule", "R14")]
    public async Task Given_ReservedPortions_When_SettingTheTotalBelowThem_Then_Returns422BelowReservedAndKeepsTheStock()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var menu = await _manager.PublishMenuAsync(Tomorrow, soup.Id);
        var order = new PlaceOrderRequest(Tomorrow, new TimeOnly(12, 0), [new PlaceOrderLineRequest(soup.Id, 4)]);
        (await (await _factory.CreateStudentAsync()).PostAsJsonAsync(ApiClientExtensions.Orders, order)).EnsureSuccessStatusCode();
        var request = new UpdateDailyMenuRequest([new MenuEntryRequest(soup.Id, 3)], [ApiClientExtensions.Noon()]);

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.DailyMenus}/{menu.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.BelowReserved");
        var entry = await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().SingleAsync());
        entry.PortionsTotal.Should().Be(10);
        entry.PortionsLeft.Should().Be(6);
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_UnknownDish_When_AddingIt_Then_Returns422UnknownMenuItemAndStoresNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var menu = await _manager.PublishMenuAsync(Tomorrow, soup.Id);
        var request = new UpdateDailyMenuRequest([new MenuEntryRequest(soup.Id, 10), new MenuEntryRequest(Guid.CreateVersion7(), 5)], [ApiClientExtensions.Noon()]);

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.DailyMenus}/{menu.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.UnknownMenuItem");
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().CountAsync())).Should().Be(1);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }
}
