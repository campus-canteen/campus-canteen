using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Reports.GetDailyReport;

public sealed class GetDailyReportEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    // R29 set aside (D61): these tests turn students away from a sold-out dish with orders larger than its share.
    private readonly CanteenApiFactory _factory = new(CanteenApiFactory.WholeDishShare);
    private HttpClient _manager = null!;

    [Fact]
    [Trait("Rule", "R8")]
    public async Task Given_OrdersInEveryStatus_When_Reporting_Then_Returns200CountingAllButCancelledPerDish()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Monday, soup.Id, pasta.Id);
        await _manager.PublishMenuAsync(Monday.AddDays(1), soup.Id);
        await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        var pickedUp = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        var canceller = await _factory.CreateStudentAsync();
        var cancelled = await canceller.PlaceOrderAsync(Monday, soup.Id);
        var noShow = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, pasta.Id);
        await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday.AddDays(1), soup.Id);
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        await canceller.CancelOrderAsync(cancelled.Id);
        await counter.MarkPickedUpAsync(pickedUp.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await counter.MarkNoShowAsync(noShow.Id);

        var response = await _manager.GetAsync(ApiClientExtensions.DailyReport(Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyReportResponse>();
        body!.Dishes.Should().Equal(
            new GetDailyReportDishResponse(pasta.Id, "Pasta", 10, 9, 1, 0, 0, 1, 0, 9, 10, 10m),
            new GetDailyReportDishResponse(soup.Id, "Tomato soup", 10, 8, 2, 1, 1, 0, 0, 8, 8, 0m));
        (body.PortionsTotal, body.PortionsOrdered, body.ToCollect, body.PickedUp, body.NoShow).Should().Be((20, 3, 1, 1, 1));
        (body.Leftover, body.Wasted, body.NoShowValue).Should().Be((17, 18, 10m));
        body.Slots.Should().Equal(new GetDailyReportSlotResponse(new TimeOnly(12, 0), new TimeOnly(12, 15), 20, 3));
        var counted = await _factory.InDatabaseAsync(db => db.Orders
            .Where(order => order.MenuDate == Monday && order.Status != OrderStatus.Cancelled)
            .SelectMany(order => order.Lines)
            .SumAsync(line => line.Quantity));
        counted.Should().Be(body.PortionsOrdered);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().AsNoTracking().Select(slot => slot.Booked).ToListAsync())).Should().BeEquivalentTo([3, 1]);
    }

    [Fact]
    [Trait("Rule", "R19")]
    public async Task Given_StudentsTurnedAwaySoldOut_When_Reporting_Then_CountsThePortionsOfThoseWhoNeverGotTheDish()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Monday, soup.Id, pasta.Id);
        var turnedAway = await _factory.CreateStudentAsync();
        var gotItLater = await _factory.CreateStudentAsync();
        await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);

        await turnedAway.PostAsJsonAsync(ApiClientExtensions.Orders, TenPortions(soup.Id));
        await gotItLater.PostAsJsonAsync(ApiClientExtensions.Orders, TenPortions(soup.Id));
        await gotItLater.PlaceOrderAsync(Monday, soup.Id);
        var response = await _manager.GetAsync(ApiClientExtensions.DailyReport(Monday));

        var body = await response.Content.ReadFromJsonAsync<GetDailyReportResponse>();
        body!.Dishes.Should().Equal(
            new GetDailyReportDishResponse(pasta.Id, "Pasta", 10, 10, 0, 0, 0, 0, 0, 10, 10, 0m),
            new GetDailyReportDishResponse(soup.Id, "Tomato soup", 10, 8, 2, 2, 0, 0, 10, 8, 8, 0m));
        body.TurnedAway.Should().Be(10);
        (await _factory.InDatabaseAsync(db => db.SoldOutRefusals.CountAsync())).Should().Be(2);
    }

    [Fact]
    public async Task Given_MenuWithoutOrders_When_Reporting_Then_Returns200WithFullStockAndNothingOrdered()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var menu = await _manager.PublishMenuAsync(Monday, soup.Id);

        var response = await _manager.GetAsync(ApiClientExtensions.DailyReport(Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyReportResponse>();
        body!.MenuId.Should().Be(menu.Id);
        body.Dishes.Should().Equal(new GetDailyReportDishResponse(soup.Id, "Tomato soup", 10, 10, 0, 0, 0, 0, 0, 10, 10, 0m));
        body.PortionsOrdered.Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_NoMenuThatDay_When_Reporting_Then_Returns404()
    {
        var response = await _manager.GetAsync(ApiClientExtensions.DailyReport(Monday));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.NotFound");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData("/api/v1/reports/daily", "DailyMenu.DateRequired")]
    [InlineData("/api/v1/reports/daily?date=2026-13-45", "Request.Malformed")]
    public async Task Given_NoDateOrABadOne_When_Reporting_Then_Returns400WithItsCode(string url, string expectedCode)
    {
        var response = await _manager.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(expectedCode);
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    private static PlaceOrderRequest TenPortions(Guid dishId) =>
        new(Monday, new TimeOnly(12, 0), [new PlaceOrderLineRequest(dishId, 10)]);

    public void Dispose()
    {
        _factory.Dispose();
    }
}
