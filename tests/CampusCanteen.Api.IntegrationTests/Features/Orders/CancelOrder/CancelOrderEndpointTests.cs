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
        var orderId = (await _client.PlaceOrderAsync(Guid.CreateVersion7(), Today, dish.Id)).Id;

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
        var orderId = (await _client.PlaceOrderAsync(Guid.CreateVersion7(), Today, dish.Id)).Id;
        _factory.Clock.Advance(TimeSpan.FromMinutes(30));

        var response = await _client.CancelOrderAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.CancelWindowClosed");
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == orderId))).Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_Cancelling_Then_Returns404AndStoresNothing()
    {
        var response = await _client.CancelOrderAsync(Guid.CreateVersion7());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.NotFound");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
