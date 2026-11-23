using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.DailyMenus.PublishDailyMenu;

public sealed class PublishDailyMenuEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_ActiveDishAndFreeDate_When_Publishing_Then_Returns201WithLocationAndStoresMenuEntriesAndSlots()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");

        var response = await _manager.PostAsJsonAsync(ApiClientExtensions.DailyMenus, ApiClientExtensions.PublishRequest(Tomorrow, soup.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<PublishDailyMenuResponse>();
        body!.Date.Should().Be(Tomorrow);
        body.Entries.Should().ContainSingle().Which.PortionsLeft.Should().Be(10);
        response.Headers.Location!.ToString().Should().EndWith($"/api/v1/daily-menus/{body.Id}");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync(m => m.Id == body.Id))).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().CountAsync())).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_MenuAlreadyPublishedForDate_When_PublishingAgain_Then_Returns409AndKeepsOneMenu()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Tomorrow, soup.Id);

        var response = await _manager.PostAsJsonAsync(ApiClientExtensions.DailyMenus, ApiClientExtensions.PublishRequest(Tomorrow, soup.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.AlreadyPublished");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync(m => m.Date == Tomorrow))).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_InactiveDish_When_Publishing_Then_Returns422InactiveAndStoresNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{soup.Id}", new UpdateMenuItemRequest("Tomato soup", "Soup", 10m, false));

        var response = await _manager.PostAsJsonAsync(ApiClientExtensions.DailyMenus, ApiClientExtensions.PublishRequest(Tomorrow, soup.Id));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.Inactive");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_YesterdayInTheCanteenTimeZone_When_Publishing_Then_Returns400DateInPastAndStoresNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");

        var response = await _manager.PostAsJsonAsync(ApiClientExtensions.DailyMenus, ApiClientExtensions.PublishRequest(new DateOnly(2026, 11, 1), soup.Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.DateInPast");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }
}
