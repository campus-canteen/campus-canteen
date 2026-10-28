namespace CampusCanteen.Api.IntegrationTests.Features.MenuItems.DeleteMenuItem;

public sealed class DeleteMenuItemEndpointTests : IDisposable
{
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public DeleteMenuItemEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_DishOnNoMenu_When_Deleting_Then_Returns204AndRemovesIt()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");

        var response = await _client.DeleteAsync($"{ApiClientExtensions.MenuItems}/{soup.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R13")]
    public async Task Given_DishOnAMenu_When_Deleting_Then_Returns409InUseAndKeepsIt()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        await _client.PublishMenuAsync(Tomorrow, soup.Id);

        var response = await _client.DeleteAsync($"{ApiClientExtensions.MenuItems}/{soup.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.InUse");
        (await _factory.InDatabaseAsync(db => db.MenuItems.AnyAsync(m => m.Id == soup.Id))).Should().BeTrue();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
