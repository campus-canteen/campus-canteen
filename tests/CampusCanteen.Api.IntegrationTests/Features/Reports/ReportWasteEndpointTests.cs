using System.Text.Json;

using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Api.Features.Reports.GetPeriodReport;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Reports;

/// <summary>
/// The waste in routes 17 and 30 over HTTP (Sprint 9 item 2): the leftover is what no order took (a cancelled order gives
/// its portions back, so they are leftover), the wasted portions add the no-shows', and the no-show value is their lines at
/// the prices they were ordered at (R32), whatever the order's payment. The raw JSON pins the new names (rule 9).
/// </summary>
public sealed class ReportWasteEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _counter = null!;

    [Fact]
    [Trait("Rule", "R8")]
    [Trait("Rule", "R32")]
    public async Task Given_ACancelANoShowAndAPickup_When_ReportingTheDayAndThePeriod_Then_BothGiveTheSameWaste()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 8.50m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var canceller = await _factory.CreateStudentAsync();
        await canceller.CancelOrderAsync((await canceller.PlaceOrderAsync(Monday, soup.Id)).Id);
        var pickedUp = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        var missed = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        await _counter.MarkPickedUpAsync(pickedUp.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await _counter.MarkNoShowAsync(missed.Id);

        var daily = await _manager.GetAsync(ApiClientExtensions.DailyReport(Monday));
        var period = await _manager.GetAsync(ApiClientExtensions.PeriodReport(Monday, Monday));

        daily.StatusCode.Should().Be(HttpStatusCode.OK);
        period.StatusCode.Should().Be(HttpStatusCode.OK);
        var day = (await daily.Content.ReadFromJsonAsync<GetDailyReportResponse>())!;
        (day.Leftover, day.Wasted, day.NoShowValue).Should().Be((8, 9, 8.50m));
        var totals = (await period.Content.ReadFromJsonAsync<GetPeriodReportResponse>())!.Totals;
        (totals.Leftover, totals.Wasted, totals.WasteRate, totals.NoShowValue).Should().Be((8, 9, 0.9, 8.50m));
        var stored = await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking()
            .Where(order => order.MenuDate == Monday && order.Status == OrderStatus.NoShow)
            .SelectMany(order => order.Lines)
            .Select(line => new { line.Quantity, line.UnitPrice })
            .ToListAsync());
        stored.Sum(line => line.Quantity * line.UnitPrice).Should().Be(day.NoShowValue);
    }

    [Fact]
    public async Task Given_ANoShow_When_ReadingTheRawJson_Then_TheWasteFieldsHaveTheirNamesAndMoneyIsANumber()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 12.50m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var missed = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await _counter.MarkNoShowAsync(missed.Id);

        var daily = await _manager.GetAsync(ApiClientExtensions.DailyReport(Monday));
        var period = await _manager.GetAsync(ApiClientExtensions.PeriodReport(Monday, Monday));

        daily.StatusCode.Should().Be(HttpStatusCode.OK);
        using var day = JsonDocument.Parse(await daily.Content.ReadAsStringAsync());
        day.RootElement.EnumerateObject().Select(property => property.Name).Should().Equal(
            "menuId", "date", "portionsTotal", "portionsOrdered", "toCollect", "pickedUp", "noShow", "turnedAway",
            "leftover", "wasted", "noShowValue", "dishes", "slots", "takings");
        day.RootElement.GetProperty("noShowValue").GetDecimal().Should().Be(12.50m);
        day.RootElement.GetProperty("dishes")[0].EnumerateObject().Select(property => property.Name).Should().Equal(
            "menuItemId", "name", "portionsTotal", "portionsLeft", "portionsOrdered", "toCollect", "pickedUp", "noShow",
            "turnedAway", "leftover", "wasted", "noShowValue");
        period.StatusCode.Should().Be(HttpStatusCode.OK);
        using var range = JsonDocument.Parse(await period.Content.ReadAsStringAsync());
        var totals = range.RootElement.GetProperty("totals");
        totals.EnumerateObject().Select(property => property.Name).Should().Equal(
            "daysWithMenu", "cooked", "ordered", "pickedUp", "noShow", "turnedAway", "noShowRate",
            "leftover", "wasted", "wasteRate", "noShowValue", "takings");
        totals.GetProperty("wasteRate").GetDouble().Should().Be(1d);
        totals.GetProperty("noShowValue").GetDecimal().Should().Be(12.50m);
        range.RootElement.GetProperty("days")[0].EnumerateObject().Select(property => property.Name).Should().Equal(
            "date", "cooked", "ordered", "pickedUp", "noShow", "turnedAway", "leftover", "wasted", "noShowValue", "takings");
        range.RootElement.GetProperty("dishes")[0].EnumerateObject().Select(property => property.Name).Should().Equal(
            "menuItemId", "name", "category", "daysOnMenu", "cooked", "ordered", "pickedUp", "noShow", "turnedAway",
            "thumbsUp", "ratings", "likedShare", "leftover", "wasted", "noShowValue");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync(order => order.Status == OrderStatus.NoShow))).Should().Be(1);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
