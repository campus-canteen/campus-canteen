using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.CancelOrder;

public sealed class CancelOrderEndpointTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public CancelOrderEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    [Trait("Rule", "R2")]
    public async Task Given_PlacedOrder_When_Cancelling_Then_Returns204AndRestoresReservations()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var placed = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), Today, dish.Id));
        var orderId = (await placed.Content.ReadFromJsonAsync<CampusCanteen.Api.Features.Orders.PlaceOrder.PlaceOrderResponse>())!.Id;

        var response = await _client.CancelOrderAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == orderId))).Status.Should().Be(OrderStatus.Cancelled);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(10);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().Select(slot => slot.Booked).SingleAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R2")]
    public async Task Given_CutoffPassed_When_Cancelling_Then_Returns422AndKeepsOrderPlaced()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var placed = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), Today, dish.Id));
        var orderId = (await placed.Content.ReadFromJsonAsync<CampusCanteen.Api.Features.Orders.PlaceOrder.PlaceOrderResponse>())!.Id;
        _factory.Clock.Advance(TimeSpan.FromMinutes(30));

        var response = await _client.CancelOrderAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.CancelWindowClosed");
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == orderId))).Status.Should().Be(OrderStatus.Placed);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
