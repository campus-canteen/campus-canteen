using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Reports.GetDailyReport;

public sealed class GetDailyReportEndpointTests : IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetDailyReportEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    [Trait("Rule", "R8")]
    public async Task Given_OrdersInEveryStatus_When_Reporting_Then_Returns200CountingAllButCancelledPerDish()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        var pasta = await _client.CreateMenuItemAsync("Pasta");
        await _client.PublishMenuAsync(Monday, soup.Id, pasta.Id);
        await _client.PublishMenuAsync(Monday.AddDays(1), soup.Id);
        await _client.PlaceOrderAsync(Guid.CreateVersion7(), Monday, soup.Id);
        var pickedUp = await _client.PlaceOrderAsync(Guid.CreateVersion7(), Monday, soup.Id);
        var cancelled = await _client.PlaceOrderAsync(Guid.CreateVersion7(), Monday, soup.Id);
        var noShow = await _client.PlaceOrderAsync(Guid.CreateVersion7(), Monday, pasta.Id);
        await _client.PlaceOrderAsync(Guid.CreateVersion7(), Monday.AddDays(1), soup.Id);
        await _client.CancelOrderAsync(cancelled.Id);
        await _client.MarkPickedUpAsync(pickedUp.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await _client.MarkNoShowAsync(noShow.Id);

        var response = await _client.GetAsync(ApiClientExtensions.DailyReport(Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyReportResponse>();
        body!.Dishes.Should().Equal(
            new GetDailyReportDishResponse(pasta.Id, "Pasta", 10, 9, 1, 0, 0, 1),
            new GetDailyReportDishResponse(soup.Id, "Tomato soup", 10, 8, 2, 1, 1, 0));
        (body.PortionsTotal, body.PortionsOrdered, body.ToCollect, body.PickedUp, body.NoShow).Should().Be((20, 3, 1, 1, 1));
        body.Slots.Should().Equal(new GetDailyReportSlotResponse(new TimeOnly(12, 0), new TimeOnly(12, 15), 20, 3));
        var counted = await _factory.InDatabaseAsync(db => db.Orders
            .Where(order => order.MenuDate == Monday && order.Status != OrderStatus.Cancelled)
            .SelectMany(order => order.Lines)
            .SumAsync(line => line.Quantity));
        counted.Should().Be(body.PortionsOrdered);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().AsNoTracking().Select(slot => slot.Booked).ToListAsync())).Should().BeEquivalentTo([3, 1]);
    }

    [Fact]
    public async Task Given_MenuWithoutOrders_When_Reporting_Then_Returns200WithFullStockAndNothingOrdered()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        var menu = await _client.PublishMenuAsync(Monday, soup.Id);

        var response = await _client.GetAsync(ApiClientExtensions.DailyReport(Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDailyReportResponse>();
        body!.MenuId.Should().Be(menu.Id);
        body.Dishes.Should().Equal(new GetDailyReportDishResponse(soup.Id, "Tomato soup", 10, 10, 0, 0, 0, 0));
        body.PortionsOrdered.Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_NoMenuThatDay_When_Reporting_Then_Returns404()
    {
        var response = await _client.GetAsync(ApiClientExtensions.DailyReport(Monday));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.NotFound");
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData("/api/v1/reports/daily", "DailyMenu.DateRequired")]
    [InlineData("/api/v1/reports/daily?date=2026-13-45", "Request.Malformed")]
    public async Task Given_NoDateOrABadOne_When_Reporting_Then_Returns400WithItsCode(string url, string expectedCode)
    {
        var response = await _client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(expectedCode);
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
