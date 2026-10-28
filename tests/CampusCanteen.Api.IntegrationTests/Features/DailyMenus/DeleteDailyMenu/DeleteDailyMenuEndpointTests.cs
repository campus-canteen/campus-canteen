using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.DailyMenus.DeleteDailyMenu;

public sealed class DeleteDailyMenuEndpointTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public DeleteDailyMenuEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Given_FutureMenuWithoutOrders_When_Deleting_Then_Returns204AndRemovesItWithItsEntriesAndSlots()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        var menu = await _client.PublishMenuAsync(Tomorrow, soup.Id);

        var response = await _client.DeleteAsync($"{ApiClientExtensions.DailyMenus}/{menu.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R14")]
    public async Task Given_MenuWithOrders_When_Deleting_Then_Returns409InUseAndKeepsIt()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        var menu = await _client.PublishMenuAsync(Tomorrow, soup.Id);
        await _factory.InDatabaseAsync(async db =>
        {
            var stored = await db.DailyMenus.Include(m => m.Slots).SingleAsync(m => m.Id == menu.Id);
            stored.BookSlot(new TimeOnly(12, 0));
            return await db.SaveChangesAsync();
        });

        var response = await _client.DeleteAsync($"{ApiClientExtensions.DailyMenus}/{menu.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.InUse");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R14")]
    public async Task Given_TodaysMenuAfterTheCutoff_When_Deleting_Then_Returns422LockedAndKeepsIt()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        var menu = await _client.PublishMenuAsync(Today, soup.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(2));

        var response = await _client.DeleteAsync($"{ApiClientExtensions.DailyMenus}/{menu.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.Locked");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(1);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
