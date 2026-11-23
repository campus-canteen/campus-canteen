using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.MarkPickedUp;

public sealed class MarkPickedUpEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;
    private HttpClient _counter = null!;

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_PlacedOrderOnMenuDate_When_MarkingPickedUp_Then_Returns204AndUpdatesOrder()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var orderId = (await _student.PlaceOrderAsync(Today, dish.Id)).Id;

        var response = await _counter.MarkPickedUpAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == orderId))).Status.Should().Be(OrderStatus.PickedUp);
    }

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_UnknownOrder_When_MarkingPickedUp_Then_Returns404()
    {
        var response = await _counter.MarkPickedUpAsync(Guid.CreateVersion7());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.NotFound");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_FutureOrder_When_MarkingPickedUpToday_Then_Returns422AndKeepsOrderPlaced()
    {
        var futureDate = Today.AddDays(1);
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(futureDate, dish.Id);
        var orderId = (await _student.PlaceOrderAsync(futureDate, dish.Id)).Id;

        var response = await _counter.MarkPickedUpAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.NotOnMenuDate");
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == orderId))).Status.Should().Be(OrderStatus.Placed);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _student = await _factory.CreateClientAsAsync(AccountRole.Student);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }
}
