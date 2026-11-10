using CampusCanteen.Api.Features.Forecast.GetDemandForecast;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.Forecast.GetDemandForecast;

/// <summary>
/// The forecast end to end. Arranged through the API on Mon 2 Nov 09:30: a menu every day of that week and 3, 2, 4, 1, 5
/// orders of one portion; then the clock moves to Sat 7 Nov, so that week is the finished history and the baseline
/// repeats it for Mon 9 to Fri 13 Nov.
/// </summary>
public sealed class GetDemandForecastEndpointTests : IDisposable
{
    private const string Route = "/api/v1/menu/forecast";
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly int[] OrdersPerDay = [3, 2, 4, 1, 5];

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetDemandForecastEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    [Trait("Rule", "R10")]
    public async Task Given_AFinishedWeekOfOrders_When_Forecasting_Then_Returns200WithLastWeekRepeatedAndChangesNoStock()
    {
        await ArrangeAWeekOfOrdersAsync();
        var stockBefore = await PortionsLeftAsync();

        var response = await _client.GetAsync($"{Route}?days=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDemandForecastResponse>();
        body.Should().BeEquivalentTo(new
        {
            Mode = "baseline",
            Model = "seasonal-naive",
            HistoryFrom = Monday,
            HistoryTo = Monday.AddDays(4),
            HistoryDays = 5,
            Note = GetDemandForecastResponse.SuggestionNote,
        });
        body!.Days.Select(day => (day.Date, day.Portions)).Should().Equal(
            (new DateOnly(2026, 11, 9), 3), (new DateOnly(2026, 11, 10), 2), (new DateOnly(2026, 11, 11), 4),
            (new DateOnly(2026, 11, 12), 1), (new DateOnly(2026, 11, 13), 5));
        (await PortionsLeftAsync()).Should().Be(stockBefore);
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().SingleAsync())).Should().BeEquivalentTo(new
        {
            Days = 5,
            HistoryDays = 5,
            Provider = "Baseline",
            Model = "seasonal-naive",
            Outcome = "ok",
            Result = "3,2,4,1,5",
        });
    }

    [Fact]
    public async Task Given_AFinishedWeekOfOrders_When_UsingTheBriefsRoute_Then_ItAnswersTheSameDays()
    {
        await ArrangeAWeekOfOrdersAsync();
        var v1 = await _client.GetFromJsonAsync<GetDemandForecastResponse>($"{Route}?days=3");

        var response = await _client.GetAsync("/api/menu/forecast?days=3");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetDemandForecastResponse>())!.Days.Should().Equal(v1!.Days);
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.CountAsync())).Should().Be(2);
    }

    [Fact]
    public async Task Given_NoOrdersYet_When_Forecasting_Then_Returns422NotEnoughHistory()
    {
        var response = await _client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Forecast.NotEnoughHistory");
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().SingleAsync())).Outcome.Should().Be("Forecast.NotEnoughHistory");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task Given_DaysOutsideOneToTen_When_Forecasting_Then_Returns400InvalidDays(int days)
    {
        var response = await _client.GetAsync($"{Route}?days={days}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Forecast.InvalidDays");
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().SingleAsync())).Days.Should().Be(days);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task ArrangeAWeekOfOrdersAsync()
    {
        var soup = await _client.CreateMenuItemAsync("Tomato soup");
        for (var day = 0; day < OrdersPerDay.Length; day++)
        {
            await _client.PublishMenuAsync(Monday.AddDays(day), soup.Id);
            for (var order = 0; order < OrdersPerDay[day]; order++)
            {
                await _client.PlaceOrderAsync(Guid.CreateVersion7(), Monday.AddDays(day), soup.Id);
            }
        }

        // Saturday 7 Nov, 09:00: Monday to Friday are finished working days.
        _factory.Clock.Advance(TimeSpan.FromDays(5) - TimeSpan.FromMinutes(30));
    }

    private Task<int> PortionsLeftAsync() =>
        _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().SumAsync(entry => entry.PortionsLeft));
}
