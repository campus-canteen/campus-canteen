using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.MarkNoShow;

public sealed class MarkNoShowEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;
    private HttpClient _counter = null!;

    [Fact]
    [Trait("Rule", "R6")]
    public async Task Given_PlacedOrderAfterPickupWindow_When_MarkingNoShow_Then_Returns204AndKeepsReservations()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var orderId = (await _student.PlaceOrderAsync(Today, dish.Id)).Id;
        _factory.Clock.Advance(TimeSpan.FromHours(2).Add(TimeSpan.FromMinutes(46)));

        var response = await _counter.MarkNoShowAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == orderId))).Status.Should().Be(OrderStatus.NoShow);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(9);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().Select(slot => slot.Booked).SingleAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R6")]
    public async Task Given_PlacedOrderBeforePickupWindowEnds_When_MarkingNoShow_Then_Returns422AndKeepsOrderPlaced()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var orderId = (await _student.PlaceOrderAsync(Today, dish.Id)).Id;

        var response = await _counter.MarkNoShowAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.TooEarlyForNoShow");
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
