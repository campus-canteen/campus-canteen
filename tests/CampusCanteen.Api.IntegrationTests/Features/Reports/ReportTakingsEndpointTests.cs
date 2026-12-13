using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Api.Features.Reports.GetPeriodReport;
using CampusCanteen.Api.Features.Reports.Shared;

namespace CampusCanteen.Api.IntegrationTests.Features.Reports;

/// <summary>
/// The takings in routes 17 and 30 over HTTP (D66): one day with every way money moves, each figure pinned, then the
/// period report giving that day the same figures and summing them with a day of its own.
/// </summary>
[Trait("Decision", "D66")]
public sealed class ReportTakingsEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly TimeOnly Noon = new(12, 0);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _counter = null!;

    [Fact]
    [Trait("Rule", "R33")]
    public async Task Given_EveryWayMoneyMoves_When_Reporting_Then_TheDaysTakingsCountOnlyWhatTheCanteenKeeps()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var pasta = await _manager.CreateMenuItemAsync("Pasta", 6m);
        await _manager.PublishMenuAsync(Monday, soup.Id, pasta.Id);
        await _manager.PublishMenuAsync(Tuesday, soup.Id);

        // Wallet, picked up: 10 taken.
        var pickedUp = await WalletStudentAsync(50m);
        var kept = await pickedUp.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        // Wallet, two soups changed to one (10 refunded), then not collected: 10 taken, all of it kept from a no-show.
        var noShow = await WalletStudentAsync(50m);
        var twoSoups = await noShow.PostAsJsonAsync(
            ApiClientExtensions.Orders, new PlaceOrderRequest(Monday, Noon, [new PlaceOrderLineRequest(soup.Id, 2)], Payment: "Wallet"));
        var missed = (await twoSoups.Content.ReadFromJsonAsync<PlaceOrderResponse>())!;
        (await noShow.UpdateOrderAsync(missed.Id, Noon, (soup.Id, 1))).EnsureSuccessStatusCode();
        // Wallet, cancelled: 10 refunded, nothing taken.
        var canceller = await WalletStudentAsync(50m);
        (await canceller.CancelOrderAsync((await canceller.PlaceOrderAsync(Monday, soup.Id, "Wallet")).Id)).EnsureSuccessStatusCode();
        // At the counter: picked up 6 taken; not collected and still to collect, nothing.
        var counterPaid = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, pasta.Id);
        var counterMissed = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        // Tuesday's wallet order: its own day only.
        await (await WalletStudentAsync(20m)).PlaceOrderAsync(Tuesday, soup.Id, "Wallet");
        await _counter.MarkPickedUpAsync(kept.Id);
        await _counter.MarkPickedUpAsync(counterPaid.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await _counter.MarkNoShowAsync(missed.Id);
        await _counter.MarkNoShowAsync(counterMissed.Id);

        var daily = await _manager.GetFromJsonAsync<GetDailyReportResponse>(ApiClientExtensions.DailyReport(Monday));
        var period = await _manager.GetFromJsonAsync<GetPeriodReportResponse>(ApiClientExtensions.PeriodReport(Monday, Tuesday));

        var monday = new TakingsResponse(TakenWallet: 20m, TakenCounter: 6m, Refunded: 20m, KeptFromNoShows: 10m);
        var tuesday = new TakingsResponse(10m, 0m, 0m, 0m);
        daily!.Takings.Should().Be(monday);
        period!.Days.Select(day => day.Takings).Should().Equal(monday, tuesday);
        period.Totals.Takings.Should().Be(new TakingsResponse(30m, 6m, 20m, 10m));
    }

    [Fact]
    public async Task Given_ADayWithOnlyTopUps_When_Reporting_Then_TakingsAreZero()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await WalletStudentAsync(100m);

        var daily = await _manager.GetFromJsonAsync<GetDailyReportResponse>(ApiClientExtensions.DailyReport(Monday));

        daily!.Takings.Should().Be(new TakingsResponse(0m, 0m, 0m, 0m));
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(1);
    }

    private async Task<HttpClient> WalletStudentAsync(decimal balance)
    {
        var student = await _factory.CreateStudentAsync();
        await _factory.FundWalletAsync(await student.AccountIdAsync(), balance);
        return student;
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
