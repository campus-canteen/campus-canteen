using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Api.Features.Reports.GetPeriodReport;
using CampusCanteen.Api.Features.Reports.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Reports.GetPeriodReport;

public sealed class GetPeriodReportEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);

    // R29 set aside (D61): these tests turn students away from a sold-out dish with orders larger than its share.
    private readonly CanteenApiFactory _factory = new(CanteenApiFactory.WholeDishShare);
    private HttpClient _manager = null!;

    [Fact]
    [Trait("Rule", "R8")]
    [Trait("Rule", "R19")]
    public async Task Given_TwoMenusWithEveryOrderStatusAndSoldOut_When_ReportingPeriod_Then_Returns200MatchingSumOfDailyReports()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Monday, soup.Id, pasta.Id);
        await _manager.PublishMenuAsync(Tuesday, soup.Id);
        await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        var pickedUp = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, soup.Id);
        var canceller = await _factory.CreateStudentAsync();
        var cancelled = await canceller.PlaceOrderAsync(Monday, soup.Id);
        var noShow = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, pasta.Id);
        var turnedAway = await _factory.CreateStudentAsync();
        await turnedAway.PostAsJsonAsync(ApiClientExtensions.Orders, TenPortions(Monday, soup.Id));
        await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Tuesday, soup.Id);
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        await canceller.CancelOrderAsync(cancelled.Id);
        await counter.MarkPickedUpAsync(pickedUp.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await counter.MarkNoShowAsync(noShow.Id);

        var response = await _manager.GetAsync(ApiClientExtensions.PeriodReport(Monday, Tuesday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetPeriodReportResponse>();
        var mondayDaily = await _manager.GetFromJsonAsync<GetDailyReportResponse>(ApiClientExtensions.DailyReport(Monday));
        var tuesdayDaily = await _manager.GetFromJsonAsync<GetDailyReportResponse>(ApiClientExtensions.DailyReport(Tuesday));
        body!.From.Should().Be(Monday);
        body.To.Should().Be(Tuesday);
        body.Days.Should().Equal(
            new GetPeriodReportDayResponse(Monday, mondayDaily!.PortionsTotal, mondayDaily.PortionsOrdered, mondayDaily.PickedUp, mondayDaily.NoShow, mondayDaily.TurnedAway, mondayDaily.Leftover, mondayDaily.Wasted, mondayDaily.NoShowValue, mondayDaily.Takings),
            new GetPeriodReportDayResponse(Tuesday, tuesdayDaily!.PortionsTotal, tuesdayDaily.PortionsOrdered, tuesdayDaily.PickedUp, tuesdayDaily.NoShow, tuesdayDaily.TurnedAway, tuesdayDaily.Leftover, tuesdayDaily.Wasted, tuesdayDaily.NoShowValue, tuesdayDaily.Takings));
        body.Totals.Should().Be(new GetPeriodReportTotalsResponse(
            2,
            mondayDaily.PortionsTotal + tuesdayDaily.PortionsTotal,
            mondayDaily.PortionsOrdered + tuesdayDaily.PortionsOrdered,
            mondayDaily.PickedUp + tuesdayDaily.PickedUp,
            mondayDaily.NoShow + tuesdayDaily.NoShow,
            mondayDaily.TurnedAway + tuesdayDaily.TurnedAway,
            0.5,
            mondayDaily.Leftover + tuesdayDaily.Leftover,
            mondayDaily.Wasted + tuesdayDaily.Wasted,
            0.9,
            mondayDaily.NoShowValue + tuesdayDaily.NoShowValue,
            TakingsResponse.Sum([mondayDaily.Takings, tuesdayDaily.Takings])));
        body.Dishes.Should().Equal(
            new GetPeriodReportDishResponse(pasta.Id, "Pasta", "Soup", 1, 10, 1, 0, 1, 0, 0, 0, null, 9, 10, 10m),
            new GetPeriodReportDishResponse(soup.Id, "Tomato soup", "Soup", 2, 20, 3, 1, 0, 10, 0, 0, null, 17, 17, 0m));
        var counted = await _factory.InDatabaseAsync(db => db.Orders
            .Where(order => order.MenuDate >= Monday && order.MenuDate <= Tuesday && order.Status != OrderStatus.Cancelled)
            .SelectMany(order => order.Lines)
            .SumAsync(line => line.Quantity));
        counted.Should().Be(body.Totals.Ordered);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_RatingsInAndOutOfThePeriod_When_ReportingPeriod_Then_CountsOnlyThePeriodsWithTheShareOfThumbsUp()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _manager.PublishMenuAsync(Tuesday, soup.Id);
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        var students = new[] { await _factory.CreateStudentAsync(), await _factory.CreateStudentAsync(), await _factory.CreateStudentAsync() };
        var monday = new[]
        {
            await students[0].PlaceOrderAsync(Monday, soup.Id),
            await students[1].PlaceOrderAsync(Monday, soup.Id),
            await students[2].PlaceOrderAsync(Monday, soup.Id),
        };
        var tuesday = await students[0].PlaceOrderAsync(Tuesday, soup.Id);
        await counter.MarkPickedUpAsync(monday[0].Id);
        await counter.MarkPickedUpAsync(monday[1].Id);
        await counter.MarkPickedUpAsync(monday[2].Id);
        await students[0].RateAsync(monday[0].Id, (soup.Id, true));
        await students[1].RateAsync(monday[1].Id, (soup.Id, true));
        await students[2].RateAsync(monday[2].Id, (soup.Id, false));
        _factory.Clock.Advance(TimeSpan.FromDays(1));
        await counter.MarkPickedUpAsync(tuesday.Id);
        await students[0].RateAsync(tuesday.Id, (soup.Id, false));

        var response = await _manager.GetAsync(ApiClientExtensions.PeriodReport(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var dish = (await response.Content.ReadFromJsonAsync<GetPeriodReportResponse>())!.Dishes.Should().ContainSingle().Subject;
        (dish.ThumbsUp, dish.Ratings, dish.LikedShare).Should().Be((2, 3, 0.6667));
        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync())).Should().Be(4);
    }

    [Fact]
    [Trait("Rule", "R31")]
    [Trait("Rule", "R27")]
    public async Task Given_ARatedPickupUndoneAndMarkedNoShow_When_ReportingPeriod_Then_ItsRatingIsNotCounted()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        var student = await _factory.CreateStudentAsync();
        var order = await student.PlaceOrderAsync(Monday, soup.Id);
        await counter.MarkPickedUpAsync(order.Id);
        await student.RateAsync(order.Id, (soup.Id, true));
        await counter.UndoOrderMarkAsync(order.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        await counter.MarkNoShowAsync(order.Id);

        var response = await _manager.GetAsync(ApiClientExtensions.PeriodReport(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var dish = (await response.Content.ReadFromJsonAsync<GetPeriodReportResponse>())!.Dishes.Should().ContainSingle().Subject;
        (dish.NoShow, dish.ThumbsUp, dish.Ratings, dish.LikedShare).Should().Be((1, 0, 0, (double?)null));
        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_PeriodWithNoMenus_When_ReportingPeriod_Then_Returns200WithEmptyListsAndZeroTotals()
    {
        var response = await _manager.GetAsync(ApiClientExtensions.PeriodReport(Monday, Tuesday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetPeriodReportResponse>();
        body!.From.Should().Be(Monday);
        body.To.Should().Be(Tuesday);
        body.Totals.Should().Be(new GetPeriodReportTotalsResponse(0, 0, 0, 0, 0, 0, 0d, 0, 0, 0d, 0m, new TakingsResponse(0m, 0m, 0m, 0m)));
        body.Days.Should().BeEmpty();
        body.Dishes.Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData("/api/v1/reports/period", "Report.PeriodRequired")]
    [InlineData("/api/v1/reports/period?from=2026-11-02", "Report.PeriodRequired")]
    [InlineData("/api/v1/reports/period?to=2026-11-02", "Report.PeriodRequired")]
    [InlineData("/api/v1/reports/period?from=2026-11-03&to=2026-11-02", "Report.InvalidPeriod")]
    [InlineData("/api/v1/reports/period?from=2026-11-01&to=2027-02-01", "Report.PeriodTooLong")]
    [InlineData("/api/v1/reports/period?from=2026-13-45&to=2026-11-02", "Request.Malformed")]
    public async Task Given_InvalidPeriod_When_ReportingPeriod_Then_Returns400WithItsCode(string url, string expectedCode)
    {
        var response = await _manager.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(expectedCode);
        (await _factory.InDatabaseAsync(db => db.DailyMenus.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    private static PlaceOrderRequest TenPortions(DateOnly date, Guid dishId) =>
        new(date, new TimeOnly(12, 0), [new PlaceOrderLineRequest(dishId, 10)]);

    public void Dispose() => _factory.Dispose();
}
