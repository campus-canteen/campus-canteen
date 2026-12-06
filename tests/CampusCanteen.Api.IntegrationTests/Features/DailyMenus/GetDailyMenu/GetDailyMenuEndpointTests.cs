using CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.DailyMenus.GetDailyMenu;

public sealed class GetDailyMenuEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);
    private static readonly int[] OutOfOrderHours = [13, 12, 14];

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_MenuOnTheDate_When_GettingByDate_Then_Returns200WithIt()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var menu = await _manager.PublishMenuAsync(Tomorrow, soup.Id);

        var response = await _manager.GetAsync($"{ApiClientExtensions.DailyMenus}/by-date/2026-11-03");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyMenuResponse>();
        body!.Id.Should().Be(menu.Id);
        body.Date.Should().Be(Tomorrow);
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_DishesWithDifferentPortions_When_GettingByDate_Then_EachHasTheMostOneOrderMayHold()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var cake = await _manager.CreateMenuItemAsync("Cake");
        var request = new PublishDailyMenuRequest(Tomorrow, [new MenuEntryRequest(soup.Id, 40), new MenuEntryRequest(cake.Id, 4)], [ApiClientExtensions.Noon()]);
        (await _manager.PostAsJsonAsync(ApiClientExtensions.DailyMenus, request)).EnsureSuccessStatusCode();

        var body = await _manager.GetFromJsonAsync<GetDailyMenuResponse>($"{ApiClientExtensions.DailyMenus}/by-date/2026-11-03");

        body!.Entries.Select(entry => (entry.MenuItemId, entry.MaxPerOrder)).Should().BeEquivalentTo([(soup.Id, 8), (cake.Id, 1)]);
    }

    [Fact]
    public async Task Given_SlotsPublishedOutOfOrder_When_GettingByDate_Then_ReturnsThemInTimeOrder()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var slots = OutOfOrderHours.Select(hour => new PickupSlotRequest(new TimeOnly(hour, 0), new TimeOnly(hour, 15), 20)).ToArray();
        (await _manager.PostAsJsonAsync(ApiClientExtensions.DailyMenus, new PublishDailyMenuRequest(Tomorrow, [new MenuEntryRequest(soup.Id, 10)], slots)))
            .EnsureSuccessStatusCode();

        var response = await _manager.GetAsync($"{ApiClientExtensions.DailyMenus}/by-date/2026-11-03");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyMenuResponse>();
        body!.Slots.Select(slot => slot.Start).Should().Equal(new TimeOnly(12, 0), new TimeOnly(13, 0), new TimeOnly(14, 0));
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().CountAsync())).Should().Be(3);
    }

    [Fact]
    public async Task Given_NoMenuOnTheDate_When_GettingByDate_Then_Returns404NotFound()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Tomorrow, soup.Id);

        var response = await _manager.GetAsync($"{ApiClientExtensions.DailyMenus}/by-date/2026-11-04");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.NotFound");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }
}
