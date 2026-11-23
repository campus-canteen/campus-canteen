using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

namespace CampusCanteen.Api.IntegrationTests.Features.MenuItems.GetMenuItems;

public sealed class GetMenuItemsEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_ActiveAndInactiveDishes_When_ListingActiveOnly_Then_Returns200WithTheActiveOnesByName()
    {
        await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.CreateMenuItemAsync("Bean soup");
        var old = await _manager.CreateMenuItemAsync("Lentil soup");
        await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{old.Id}", new UpdateMenuItemRequest("Lentil soup", "Soup", 10m, false));

        var response = await _manager.GetAsync($"{ApiClientExtensions.MenuItems}?isActive=true");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMenuItemsResponse>();
        body!.Items.Select(item => item.Name).Should().Equal("Bean soup", "Tomato soup");
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(3);
    }

    [Fact]
    public async Task Given_ActiveFilterThatIsNotABoolean_When_Listing_Then_Returns400Malformed()
    {
        await _manager.CreateMenuItemAsync("Tomato soup");

        var response = await _manager.GetAsync($"{ApiClientExtensions.MenuItems}?isActive=maybe");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Request.Malformed");
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(1);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }
}
