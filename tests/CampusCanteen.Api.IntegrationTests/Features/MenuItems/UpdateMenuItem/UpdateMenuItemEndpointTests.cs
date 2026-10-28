using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

namespace CampusCanteen.Api.IntegrationTests.Features.MenuItems.UpdateMenuItem;

public sealed class UpdateMenuItemEndpointTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public UpdateMenuItemEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_ExistingDish_When_Updating_Then_Returns200AndStoresTheChange()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");

        var response = await _client.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{soup.Id}", new UpdateMenuItemRequest("Lentil soup", "Starter", 13m, false));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UpdateMenuItemResponse>();
        body.Should().BeEquivalentTo(new UpdateMenuItemResponse(soup.Id, "Lentil soup", "Starter", 13m, false));
        var stored = await _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().SingleAsync());
        stored.Name.Should().Be("Lentil soup");
        stored.Price.Amount.Should().Be(13m);
        stored.IsActive.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_NameOfAnotherDish_When_Renaming_Then_Returns409DuplicateNameAndStoresNothing()
    {
        await _client.CreateMenuItemAsync("Tomato soup");
        var pasta = await _client.CreateMenuItemAsync("Pasta");

        var response = await _client.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{pasta.Id}", new UpdateMenuItemRequest("Tomato soup", "Soup", 99m, null));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.DuplicateName");
        var names = await _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().OrderBy(m => m.Name).Select(m => m.Name).ToListAsync());
        names.Should().Equal("Pasta", "Tomato soup");
    }

    [Fact]
    public async Task Given_UnknownId_When_Updating_Then_Returns404NotFoundAndStoresNothing()
    {
        var unknown = Guid.CreateVersion7();

        var response = await _client.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{unknown}", new UpdateMenuItemRequest("Soup", "Soup", 10m, null));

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
