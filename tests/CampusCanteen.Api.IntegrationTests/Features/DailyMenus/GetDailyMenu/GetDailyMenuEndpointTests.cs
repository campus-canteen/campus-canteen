using CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.DailyMenus.GetDailyMenu;

public sealed class GetDailyMenuEndpointTests : IDisposable
{
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);
    private static readonly int[] OutOfOrderHours = [13, 12, 14];

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetDailyMenuEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_MenuOnTheDate_When_GettingByDate_Then_Returns200WithIt()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        var menu = await _client.PublishMenuAsync(Tomorrow, soup.Id);

        var response = await _client.GetAsync($"{ApiClientExtensions.DailyMenus}/by-date/2026-11-03");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyMenuResponse>();
        body!.Id.Should().Be(menu.Id);
        body.Date.Should().Be(Tomorrow);
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_SlotsPublishedOutOfOrder_When_GettingByDate_Then_ReturnsThemInTimeOrder()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        var slots = OutOfOrderHours.Select(hour => new PickupSlotRequest(new TimeOnly(hour, 0), new TimeOnly(hour, 15), 20)).ToArray();
        (await _client.PostAsJsonAsync(ApiClientExtensions.DailyMenus, new PublishDailyMenuRequest(Tomorrow, [new MenuEntryRequest(soup.Id, 10)], slots)))
            .EnsureSuccessStatusCode();

        var response = await _client.GetAsync($"{ApiClientExtensions.DailyMenus}/by-date/2026-11-03");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyMenuResponse>();
        body!.Slots.Select(slot => slot.Start).Should().Equal(new TimeOnly(12, 0), new TimeOnly(13, 0), new TimeOnly(14, 0));
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().CountAsync())).Should().Be(3);
    }

    [Fact]
    public async Task Given_NoMenuOnTheDate_When_GettingByDate_Then_Returns404NotFound()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        await _client.PublishMenuAsync(Tomorrow, soup.Id);

        var response = await _client.GetAsync($"{ApiClientExtensions.DailyMenus}/by-date/2026-11-04");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.NotFound");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
