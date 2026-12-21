using System.Text.Json;

using CampusCanteen.Api.Features.Forecast.GetForecastBacktest;

namespace CampusCanteen.Api.IntegrationTests.Features.Forecast.GetForecastBacktest;

/// <summary>
/// On the test clock (Mon 2 Nov 2026 09:30), moved past the arranged weeks: the weekly backtest of D73 over the history's
/// finished weeks, every candidate on the same weeks.
/// </summary>
public sealed class GetForecastBacktestEndpointTests : IAsyncLifetime, IDisposable
{
    private const string Route = "/api/v1/menu/forecast/backtest";
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly int[] OrdersPerDay = [3, 2, 4, 1, 5];

    private CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    [Trait("Rule", "R10")]
    public async Task Given_ThreeFinishedWeeks_When_Comparing_Then_TheMedianAndBaselineOverTheTwoWeeksWithHistoryAndNoStateChanged()
    {
        await ArrangeHistoryAsync(WorkingDays(3));
        await MoveToSaturdayAfterAsync(weeks: 3);

        var response = await _manager.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetForecastBacktestResponse>();
        body!.Served.Should().Be("seasonal-naive");
        body.Models.Select(model => (model.Model, model.Mae)).Should().Equal(("seasonal-naive", 0d), ("seasonal-median-3", 0d));
        body.Weeks.Select(week => (week.WeekOf, week.Days)).Should().Equal((Monday.AddDays(7), 5), (Monday.AddDays(14), 5));
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().CountAsync())).Should().Be(45);
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_SixFinishedWeeksAndMlNet_When_ComparingTheLastWeek_Then_SsaIsServedAndComparedWithTheOthers()
    {
        _factory.Dispose();
        _factory = new CanteenApiFactory(("Ai:Provider", "MlNet"));
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        await ArrangeHistoryAsync(WorkingDays(6));
        await MoveToSaturdayAfterAsync(weeks: 6);

        var response = await _manager.GetAsync($"{Route}?weeks=1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetForecastBacktestResponse>();
        body!.Served.Should().Be("ssa-w10-s60-rauto");
        body.Models.Select(model => model.Model).Should().Equal("ssa-w10-s60-rauto", "seasonal-median-3", "seasonal-naive");
        body.Weeks.Select(week => week.WeekOf).Should().Equal(Monday.AddDays(35));
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().CountAsync())).Should().Be(90);
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_ThreeFinishedWeeks_When_Comparing_Then_TheJsonHasTheseNames()
    {
        await ArrangeHistoryAsync(WorkingDays(3));
        await MoveToSaturdayAfterAsync(weeks: 3);

        var response = await _manager.GetAsync($"{Route}?weeks=1");

        var json = JsonElement.Parse(await response.Content.ReadAsStringAsync());
        json.EnumerateObject().Select(property => property.Name).Should().Equal("served", "models", "weeks");
        json.GetProperty("models")[0].EnumerateObject().Select(property => property.Name).Should().Equal("model", "mae");
        var week = json.GetProperty("weeks")[0];
        week.EnumerateObject().Select(property => property.Name).Should().Equal("weekOf", "days", "errors");
        week.GetProperty("weekOf").GetString().Should().Be("2026-11-16");
        week.GetProperty("errors")[0].GetProperty("mae").GetDouble().Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().CountAsync())).Should().Be(45);
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_OneFinishedWeek_When_Comparing_Then_Returns422AndChangesNoState()
    {
        await ArrangeHistoryAsync(WorkingDays(1));
        await MoveToSaturdayAfterAsync(weeks: 1);

        var response = await _manager.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Forecast.NotEnoughHistory");
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Given_WeeksOutsideOneToTwenty_When_Comparing_Then_Returns400(int weeks)
    {
        var response = await _manager.GetAsync($"{Route}?weeks={weeks}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Forecast.InvalidBacktestWeeks");
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();

    private static DateOnly[] WorkingDays(int weeks) =>
    [
        .. Enumerable.Range(0, 7 * weeks).Select(Monday.AddDays)
            .Where(date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)),
    ];

    /// <summary>To the Saturday after the last arranged week, 09:30, and the manager signed in again (the jump outlives the cookie).</summary>
    private async Task MoveToSaturdayAfterAsync(int weeks)
    {
        _factory.Clock.Advance(TimeSpan.FromDays((7 * weeks) - 2));
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
    }

    private async Task ArrangeHistoryAsync(DateOnly[] dates)
    {
        var students = new List<HttpClient>();
        for (var index = 0; index < OrdersPerDay.Max(); index++)
        {
            students.Add(await _factory.CreateStudentAsync());
        }

        var dish = await _manager.CreateMenuItemAsync("Tomato soup (SYNTHETIC)");
        for (var day = 0; day < dates.Length; day++)
        {
            await _manager.PublishMenuAsync(dates[day], dish.Id);
            for (var order = 0; order < OrdersPerDay[day % OrdersPerDay.Length]; order++)
            {
                await students[order].PlaceOrderAsync(dates[day], dish.Id);
            }
        }
    }
}
