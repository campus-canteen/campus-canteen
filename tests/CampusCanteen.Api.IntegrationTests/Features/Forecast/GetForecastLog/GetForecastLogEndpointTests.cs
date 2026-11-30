using System.Text;

using CampusCanteen.Api.Features.Forecast.GetForecastLog;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Forecast.GetForecastLog;

/// <summary>
/// The forecast log as a CSV download for the administrator (README §10.8, D37, D51). Rows are arranged through the
/// API: the manager asks for a forecast on Mon 2 Nov with no history yet, and each request is logged.
/// </summary>
public sealed class GetForecastLogEndpointTests : IAsyncLifetime, IDisposable
{
    private const string Forecast = "/api/v1/menu/forecast";
    private static readonly byte[] ByteOrderMark = [0xEF, 0xBB, 0xBF];

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _administrator = null!;
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_TwoForecastsOnMonday_When_DownloadingMonday_Then_Returns200AnAttachedCsvWithBothRowsOldestFirst()
    {
        await _manager.GetAsync($"{Forecast}?days=0");
        _factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await _manager.GetAsync($"{Forecast}?days=5");
        var stored = await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().OrderBy(entry => entry.AtUtc).ToListAsync());

        var response = await _administrator.GetAsync(Logs("2026-11-02", "2026-11-02"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.ToString().Should().Be("text/csv; charset=utf-8");
        response.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");
        response.Content.Headers.ContentDisposition.FileName.Should().Be("campuscanteen-forecast-log-2026-11-02-2026-11-02.csv");
        var bytes = await response.Content.ReadAsByteArrayAsync();
        bytes.Take(3).Should().Equal(ByteOrderMark);
        var lines = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3).Split("\r\n");
        lines[0].Should().Be(string.Join(',', GetForecastLogResponse.Header));
        lines.Skip(1).Select(line => line.Split(',')[0]).Should().Equal(stored[0].Id.ToString(), stored[1].Id.ToString(), string.Empty);
        lines[1].Should().StartWith($"{stored[0].Id},2026-11-02T07:30:00.000Z,0,,,0,");
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.CountAsync())).Should().Be(2);
    }

    [Fact]
    public async Task Given_AForecastOnMonday_When_DownloadingTuesday_Then_Returns200WithOnlyTheHeader()
    {
        await _manager.GetAsync(Forecast);

        var response = await _administrator.GetAsync(Logs("2026-11-03", "2026-11-03"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3).Should().Be(string.Join(',', GetForecastLogResponse.Header) + "\r\n");
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.CountAsync())).Should().Be(1);
    }

    [Theory]
    [InlineData("?from=2026-11-02")]
    [InlineData("?to=2026-11-02")]
    [InlineData("?from=2026-11-03&to=2026-11-02")]
    [InlineData("?from=2026-01-01&to=2027-01-02")]
    public async Task Given_AMissingReversedOrTooLongRange_When_Downloading_Then_Returns400InvalidLogRange(string queryString)
    {
        var response = await _administrator.GetAsync($"/api/v1/forecast/logs{queryString}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Forecast.InvalidLogRange");
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _administrator = await _factory.CreateClientAsAsync(AccountRole.Administrator);
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();

    private static string Logs(string from, string to) => $"/api/v1/forecast/logs?from={from}&to={to}";
}
