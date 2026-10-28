using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

namespace CampusCanteen.Api.IntegrationTests.Features.MenuItems.GetMenuItemById;

public sealed class GetMenuItemByIdEndpointTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetMenuItemByIdEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_ExistingDish_When_GettingById_Then_Returns200WithItAndChangesNothing()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup", 12.5m);

        var response = await _client.GetAsync($"{ApiClientExtensions.MenuItems}/{soup.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMenuItemByIdResponse>();
        body.Should().BeEquivalentTo(new GetMenuItemByIdResponse(soup.Id, "Tomato soup", "Soup", 12.5m, true));
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_UnknownId_When_GettingById_Then_Returns404NotFound()
    {
        var unknown = Guid.CreateVersion7();

        var response = await _client.GetAsync($"{ApiClientExtensions.MenuItems}/{unknown}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.NotFound");
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
