using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.MarkPickedUp;

public sealed class MarkPickedUpEndpointTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public MarkPickedUpEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_PlacedOrderOnMenuDate_When_MarkingPickedUp_Then_Returns204AndUpdatesOrder()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var placed = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), Today, dish.Id));
        var orderId = (await placed.Content.ReadFromJsonAsync<CampusCanteen.Api.Features.Orders.PlaceOrder.PlaceOrderResponse>())!.Id;

        var response = await _client.MarkPickedUpAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == orderId))).Status.Should().Be(OrderStatus.PickedUp);
    }

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_UnknownOrder_When_MarkingPickedUp_Then_Returns404()
    {
        var response = await _client.MarkPickedUpAsync(Guid.CreateVersion7());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.NotFound");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_FutureOrder_When_MarkingPickedUpToday_Then_Returns422AndKeepsOrderPlaced()
    {
        var futureDate = Today.AddDays(1);
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(futureDate, dish.Id);
        var placed = await _client.PostAsJsonAsync(
            ApiClientExtensions.Orders,
            ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), futureDate, dish.Id));
        var orderId = (await placed.Content.ReadFromJsonAsync<CampusCanteen.Api.Features.Orders.PlaceOrder.PlaceOrderResponse>())!.Id;

        var response = await _client.MarkPickedUpAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.NotOnMenuDate");
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == orderId))).Status.Should().Be(OrderStatus.Placed);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
