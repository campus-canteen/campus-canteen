using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

namespace CampusCanteen.Api.IntegrationTests.Features.MenuItems.CreateMenuItem;

public sealed class CreateMenuItemEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_ValidDish_When_Creating_Then_Returns201WithLocationAndStoresIt()
    {
        var request = new CreateMenuItemRequest(" Tomato soup ", "Soup", 12.5m);

        var response = await _manager.PostAsJsonAsync(ApiClientExtensions.MenuItems, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateMenuItemResponse>();
        body!.Name.Should().Be("Tomato soup");
        body.Price.Should().Be(12.5m);
        body.IsActive.Should().BeTrue();
        response.Headers.Location!.ToString().Should().EndWith($"/api/v1/menu-items/{body.Id}");
        var stored = await _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().SingleAsync());
        stored.Id.Should().Be(body.Id);
        stored.Price.Amount.Should().Be(12.5m);
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_NameTakenInOtherCase_When_Creating_Then_Returns409DuplicateNameAndStoresNothing()
    {
        await _manager.CreateMenuItemAsync("Tomato soup");

        var response = await _manager.PostAsJsonAsync(ApiClientExtensions.MenuItems, new CreateMenuItemRequest("TOMATO SOUP", "Soup", 10m));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.DuplicateName");
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_PriceOfZero_When_Creating_Then_Returns400InvalidPriceAndStoresNothing()
    {
        var request = new CreateMenuItemRequest("Tomato soup", "Soup", 0m);

        var response = await _manager.PostAsJsonAsync(ApiClientExtensions.MenuItems, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.InvalidPrice");
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }
}
