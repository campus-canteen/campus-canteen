using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.MarkNoShow;

public sealed class MarkNoShowEndpointTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public MarkNoShowEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    [Trait("Rule", "R6")]
    public async Task Given_PlacedOrderAfterPickupWindow_When_MarkingNoShow_Then_Returns204AndKeepsReservations()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var placed = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), Today, dish.Id));
        var orderId = (await placed.Content.ReadFromJsonAsync<CampusCanteen.Api.Features.Orders.PlaceOrder.PlaceOrderResponse>())!.Id;
        _factory.Clock.Advance(TimeSpan.FromHours(2).Add(TimeSpan.FromMinutes(46)));

        var response = await _client.MarkNoShowAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == orderId))).Status.Should().Be(OrderStatus.NoShow);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(9);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().Select(slot => slot.Booked).SingleAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R6")]
    public async Task Given_PlacedOrderBeforePickupWindowEnds_When_MarkingNoShow_Then_Returns422AndKeepsOrderPlaced()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var placed = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), Today, dish.Id));
        var orderId = (await placed.Content.ReadFromJsonAsync<CampusCanteen.Api.Features.Orders.PlaceOrder.PlaceOrderResponse>())!.Id;

        var response = await _client.MarkNoShowAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.TooEarlyForNoShow");
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == orderId))).Status.Should().Be(OrderStatus.Placed);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
