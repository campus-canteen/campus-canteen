using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.PlaceOrder;

public sealed class PlaceOrderEndpointTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public PlaceOrderEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_PublishedMenu_When_PlacingOrder_Then_Returns201AndReservesStock()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var studentId = Guid.CreateVersion7();

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(studentId, Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        body!.StudentId.Should().Be(studentId);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(9);
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_CutoffPassed_When_PlacingOrder_Then_Returns422AndStoresNothing()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        _factory.Clock.Advance(TimeSpan.FromMinutes(30));

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.OrdersClosed");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_InsufficientStock_When_PlacingOrder_Then_Returns409AndKeepsStock()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var request = new PlaceOrderRequest(
            Guid.CreateVersion7(),
            Today,
            new TimeOnly(12, 0),
            [new PlaceOrderLineRequest(dish.Id, 11)]);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.SoldOut");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(10);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
