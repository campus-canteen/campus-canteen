using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.DailyMenus.GetDailyMenus;

public sealed class GetDailyMenusEndpointTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetDailyMenusEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_MenusOnThreeDays_When_ListingARange_Then_Returns200WithTheMenusInsideItByDate()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        var thursday = await _client.PublishMenuAsync(new DateOnly(2026, 11, 5), soup.Id);
        var tuesday = await _client.PublishMenuAsync(new DateOnly(2026, 11, 3), soup.Id);
        await _client.PublishMenuAsync(new DateOnly(2026, 11, 9), soup.Id);

        var response = await _client.GetAsync($"{ApiClientExtensions.DailyMenus}?from=2026-11-03&to=2026-11-06");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyMenusResponse>();
        body!.Items.Select(menu => menu.Id).Should().Equal(tuesday.Id, thursday.Id);
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(3);
    }

    [Fact]
    public async Task Given_FromAfterTo_When_Listing_Then_Returns400InvalidDateRange()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        await _client.PublishMenuAsync(new DateOnly(2026, 11, 3), soup.Id);

        var response = await _client.GetAsync($"{ApiClientExtensions.DailyMenus}?from=2026-11-06&to=2026-11-03");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.InvalidDateRange");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
