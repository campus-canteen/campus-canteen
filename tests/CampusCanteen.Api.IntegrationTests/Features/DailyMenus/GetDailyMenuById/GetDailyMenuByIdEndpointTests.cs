using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

namespace CampusCanteen.Api.IntegrationTests.Features.DailyMenus.GetDailyMenuById;

public sealed class GetDailyMenuByIdEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_PublishedMenu_When_GettingById_Then_Returns200WithEntriesAndSlots()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var menu = await _manager.PublishMenuAsync(Tomorrow, soup.Id);

        var response = await _manager.GetAsync($"{ApiClientExtensions.DailyMenus}/{menu.Id}");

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

        var response = await _manager.GetAsync($"{ApiClientExtensions.DailyMenus}/{unknown}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.NotFound");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }
}
