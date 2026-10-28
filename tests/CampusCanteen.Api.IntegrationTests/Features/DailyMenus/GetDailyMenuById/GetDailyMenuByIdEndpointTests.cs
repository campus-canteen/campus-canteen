using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

namespace CampusCanteen.Api.IntegrationTests.Features.DailyMenus.GetDailyMenuById;

public sealed class GetDailyMenuByIdEndpointTests : IDisposable
{
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetDailyMenuByIdEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_PublishedMenu_When_GettingById_Then_Returns200WithEntriesAndSlots()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        var menu = await _client.PublishMenuAsync(Tomorrow, soup.Id);

        var response = await _client.GetAsync($"{ApiClientExtensions.DailyMenus}/{menu.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyMenuByIdResponse>();
        body!.Id.Should().Be(menu.Id);
        body.Entries.Should().ContainSingle().Which.MenuItemId.Should().Be(soup.Id);
        body.Slots.Should().ContainSingle().Which.Capacity.Should().Be(20);
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_UnknownId_When_GettingById_Then_Returns404NotFound()
    {
        var unknown = Guid.CreateVersion7();

        var response = await _client.GetAsync($"{ApiClientExtensions.DailyMenus}/{unknown}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.NotFound");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
