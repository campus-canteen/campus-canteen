using CampusCanteen.Api.Features.Forecast.GetForecastAccuracy;

namespace CampusCanteen.Api.IntegrationTests.Features.Forecast.GetForecastAccuracy;

/// <summary>On the test clock (Mon 2 Nov 2026 09:30), the accuracy query scores only finished working days.</summary>
public sealed class GetForecastAccuracyEndpointTests : IAsyncLifetime, IDisposable
{
    private const string Route = "/api/v1/menu/forecast/accuracy";
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly int[] OrdersPerDay = [3, 2, 4, 1, 5];
    private static readonly DateOnly[] FifteenWorkingDays =
    [
        .. Enumerable.Range(0, 21).Select(Monday.AddDays)
            .Where(date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)),
    ];

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    [Trait("Rule", "R10")]
    public async Task Given_ThreeFinishedWeeks_When_EvaluatingDefaultDays_Then_ReturnsTenRowsAndChangesNoState()
    {
        await ArrangeHistoryAsync(FifteenWorkingDays);
        _factory.Clock.Advance(TimeSpan.FromDays(19) - TimeSpan.FromMinutes(30));
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

        var response = await _manager.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetForecastAccuracyResponse>();
        body.Should().NotBeNull();
        body!.Model.Should().Be("seasonal-naive");
        body.Days.Should().HaveCount(10);
        body.Days.Select(day => day.Date).Should().Equal(
            new DateOnly(2026, 11, 9), new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 11), new DateOnly(2026, 11, 12), new DateOnly(2026, 11, 13),
            new DateOnly(2026, 11, 16), new DateOnly(2026, 11, 17), new DateOnly(2026, 11, 18), new DateOnly(2026, 11, 19), new DateOnly(2026, 11, 20));
        body.Days.Select(day => (day.Ordered, day.Forecast, day.Baseline)).Should().Equal(
            (3, 3, 3), (2, 2, 2), (4, 4, 4), (1, 1, 1), (5, 5, 5),
            (3, 3, 3), (2, 2, 2), (4, 4, 4), (1, 1, 1), (5, 5, 5));
        (body.ForecastMae, body.ForecastMape, body.BaselineMae, body.BaselineMape).Should().Be((0d, 0d, 0d, 0d));
        (await _factory.InDatabaseAsync(db => db.DailyMenus.AsNoTracking().CountAsync())).Should().Be(15);
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().CountAsync())).Should().Be(45);
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_OneFinishedWeek_When_EvaluatingFiveDays_Then_Returns422AndChangesNoState()
    {
        await ArrangeHistoryAsync(FifteenWorkingDays[..5]);
        _factory.Clock.Advance(TimeSpan.FromDays(5) - TimeSpan.FromMinutes(30));

        var response = await _manager.GetAsync($"{Route}?days=5");

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Forecast.NotEnoughHistory");
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().CountAsync())).Should().Be(15);
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(21)]
    public async Task Given_DaysOutsideFiveToTwenty_When_Evaluating_Then_Returns400AndChangesNoState(int days)
    {
        var response = await _manager.GetAsync($"{Route}?days={days}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Forecast.InvalidAccuracyDays");
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();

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
