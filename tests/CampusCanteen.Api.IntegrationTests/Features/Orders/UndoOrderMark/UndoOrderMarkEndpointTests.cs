using CampusCanteen.Api.Features.Orders.GetDayOrders;
using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.UndoOrderMark;

public sealed class UndoOrderMarkEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;
    private HttpClient _counter = null!;

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_PickedUpOrderOnMenuDate_When_UndoingMark_Then_Returns204RestoresPlacedAndUpdatesReadsWithoutMovingStock()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var orderId = (await _student.PlaceOrderAsync(Today, dish.Id)).Id;
        await _counter.MarkPickedUpAsync(orderId);

        var response = await _counter.UndoOrderMarkAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId))).Status.Should().Be(OrderStatus.Placed);

        var dayOrders = await _counter.GetFromJsonAsync<GetDayOrdersResponse>($"/api/v1/orders?date={Today:yyyy-MM-dd}");
        dayOrders!.Items.Should().ContainSingle(item => item.Id == orderId && item.Status == nameof(OrderStatus.Placed));

        var report = await _manager.GetFromJsonAsync<GetDailyReportResponse>(ApiClientExtensions.DailyReport(Today));
        report!.PortionsOrdered.Should().Be(1);
        report.ToCollect.Should().Be(1);
        report.PickedUp.Should().Be(0);
        report.NoShow.Should().Be(0);
        report.Dishes.Should().ContainSingle(d => d.PortionsLeft == 9);
        report.Slots.Should().ContainSingle(s => s.Booked == 1);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_NoShowOrderOnMenuDate_When_UndoingMark_Then_Returns204AndRestoresPlaced()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var orderId = (await _student.PlaceOrderAsync(Today, dish.Id)).Id;
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await _counter.MarkNoShowAsync(orderId);

        var response = await _counter.UndoOrderMarkAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId))).Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_PickedUpOrderOnAnotherDay_When_UndoingMark_Then_Returns422AndKeepsPickedUp()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var orderId = (await _student.PlaceOrderAsync(Today, dish.Id)).Id;
        await _counter.MarkPickedUpAsync(orderId);
        _factory.Clock.Advance(TimeSpan.FromDays(1));

        var response = await _counter.UndoOrderMarkAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.NotOnMenuDate");
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId))).Status.Should().Be(OrderStatus.PickedUp);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_PlacedOrder_When_UndoingMark_Then_Returns409AndKeepsPlaced()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var orderId = (await _student.PlaceOrderAsync(Today, dish.Id)).Id;

        var response = await _counter.UndoOrderMarkAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.InvalidTransition");
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId))).Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_CancelledOrder_When_UndoingMark_Then_Returns409AndKeepsCancelled()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var orderId = (await _student.PlaceOrderAsync(Today, dish.Id)).Id;
        await _student.CancelOrderAsync(orderId);

        var response = await _counter.UndoOrderMarkAsync(orderId);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.InvalidTransition");
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId))).Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_UndoingMark_Then_Returns404()
    {
        var response = await _counter.UndoOrderMarkAsync(Guid.CreateVersion7());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.NotFound");
    }

    [Fact]
    public async Task Given_MalformedId_When_UndoingMark_Then_Returns404UnknownRoute()
    {
        var response = await _counter.PostAsync("/api/v1/orders/not-a-guid/undo-mark", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Request.UnknownRoute");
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
