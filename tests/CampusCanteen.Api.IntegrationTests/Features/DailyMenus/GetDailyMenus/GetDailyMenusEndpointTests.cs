using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.DailyMenus.GetDailyMenus;

public sealed class GetDailyMenusEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_MenusOnThreeDays_When_ListingARange_Then_Returns200WithTheMenusInsideItByDate()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var thursday = await _manager.PublishMenuAsync(new DateOnly(2026, 11, 5), soup.Id);
        var tuesday = await _manager.PublishMenuAsync(new DateOnly(2026, 11, 3), soup.Id);
        await _manager.PublishMenuAsync(new DateOnly(2026, 11, 9), soup.Id);

        var response = await _manager.GetAsync($"{ApiClientExtensions.DailyMenus}?from=2026-11-03&to=2026-11-06");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyMenusResponse>();
        body!.Items.Select(menu => menu.Id).Should().Equal(tuesday.Id, thursday.Id);
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(3);
    }

    [Fact]
    public async Task Given_FromAfterTo_When_Listing_Then_Returns400InvalidDateRange()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(new DateOnly(2026, 11, 3), soup.Id);

        var response = await _manager.GetAsync($"{ApiClientExtensions.DailyMenus}?from=2026-11-06&to=2026-11-03");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.InvalidDateRange");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }
}
