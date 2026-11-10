using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Forecast.GetDemandForecast;
using CampusCanteen.Forecasting;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Forecast.GetDemandForecast;

/// <summary>
/// The clock is Mon 2 Nov 2026 09:30, before the cutoff: the history ends Fri 30 Oct, the targets start Tue 3 Nov, and
/// the forecasters forecast Mon 2 Nov too (today, unfinished), which the response drops.
/// </summary>
public sealed class GetDemandForecastHandlerTests
{
    private static readonly HostInfo Host = new("test host", "Test OS", "X64", "Test CPU", 8, 16_000, ".NET 10");

    // Two working weeks, Mon 19 Oct to Fri 30 Oct: the second week is the one the baseline repeats.
    private static readonly DemandDay[] TwoWeeks =
    [
        new(new DateOnly(2026, 10, 19), 500), new(new DateOnly(2026, 10, 20), 450), new(new DateOnly(2026, 10, 21), 420),
        new(new DateOnly(2026, 10, 22), 400), new(new DateOnly(2026, 10, 23), 300), new(new DateOnly(2026, 10, 26), 510),
        new(new DateOnly(2026, 10, 27), 460), new(new DateOnly(2026, 10, 28), 430), new(new DateOnly(2026, 10, 29), 410),
        new(new DateOnly(2026, 10, 30), 320),
    ];

    private readonly FakeForecastLog _log = new();

    [Fact]
    [Trait("Rule", "R10")]
    public async Task Given_TwoWeeksAndTheBaseline_When_Forecasting_Then_EachTargetRepeatsItsWeekdayFromLastWeek()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), TwoWeeks);

        var result = await handler.HandleAsync(new GetDemandForecastQuery(5), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new
        {
            Mode = "baseline",
            Model = "seasonal-naive",
            HistoryFrom = new DateOnly(2026, 10, 19),
            HistoryTo = new DateOnly(2026, 10, 30),
            HistoryDays = 10,
            Note = GetDemandForecastResponse.SuggestionNote,
        });
        result.Value.Days.Should().Equal(
            new GetDemandForecastDayResponse(new DateOnly(2026, 11, 3), 460, 460, 460),
            new GetDemandForecastDayResponse(new DateOnly(2026, 11, 4), 430, 430, 430),
            new GetDemandForecastDayResponse(new DateOnly(2026, 11, 5), 410, 410, 410),
            new GetDemandForecastDayResponse(new DateOnly(2026, 11, 6), 320, 320, 320),
            new GetDemandForecastDayResponse(new DateOnly(2026, 11, 9), 510, 510, 510));
    }

    [Fact]
    public async Task Given_TheFake_When_Forecasting_Then_TheTargetsAreItsLastStepsWithTheirIntervals()
    {
        var handler = CreateHandler(new FakeDemandForecaster(), TwoWeeks);

        var result = await handler.HandleAsync(new GetDemandForecastQuery(2), CancellationToken.None);

        result.Value.Mode.Should().Be("fake");
        result.Value.Days.Should().Equal(
            new GetDemandForecastDayResponse(new DateOnly(2026, 11, 3), 120, 110, 130),
            new GetDemandForecastDayResponse(new DateOnly(2026, 11, 4), 130, 120, 140));
    }

    [Fact]
    public async Task Given_AForecasterThatCannotAnswer_When_Forecasting_Then_TheBaselineAnswersAndTheLogKeepsWhy()
    {
        var handler = CreateHandler(new FailingForecaster(), TwoWeeks);

        var result = await handler.HandleAsync(new GetDemandForecastQuery(1), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new { Mode = "baseline", Model = "seasonal-naive" });
        _log.Entries.Single().Should().BeEquivalentTo(new
        {
            Provider = "Baseline",
            Model = "seasonal-naive",
            Mode = "baseline",
            FallbackReason = "Forecast.Test",
            Outcome = "ok",
            Result = "460",
        });
    }

    [Fact]
    public async Task Given_AForecast_When_Forecasting_Then_OneLogRowHasTheRequestTheHistoryAndTheMachine()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), TwoWeeks);

        await handler.HandleAsync(new GetDemandForecastQuery(5), CancellationToken.None);

        _log.Entries.Single().Should().BeEquivalentTo(new
        {
            AtUtc = new DateTime(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc),
            Days = 5,
            HistoryFrom = new DateOnly(2026, 10, 19),
            HistoryTo = new DateOnly(2026, 10, 30),
            HistoryDays = 10,
            FallbackReason = (string?)null,
            Outcome = "ok",
            Result = "460,430,410,320,510",
            HostLabel = "test host",
            Os = "Test OS",
            Architecture = "X64",
            Cpu = "Test CPU",
            Cores = 8,
            MemoryMb = 16_000L,
            Runtime = ".NET 10",
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task Given_DaysOutsideOneToTen_When_Forecasting_Then_ReturnsInvalidDaysAndLogsTheRefusal(int days)
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), TwoWeeks);

        var result = await handler.HandleAsync(new GetDemandForecastQuery(days), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.InvalidDays");
        _log.Entries.Single().Should().BeEquivalentTo(new { Days = days, Outcome = "Forecast.InvalidDays", Model = (string?)null, HistoryDays = 0 });
    }

    [Fact]
    public async Task Given_NoOrdersYet_When_ForecastingWithTheFake_Then_ReturnsNotEnoughHistory()
    {
        var handler = CreateHandler(new FakeDemandForecaster());

        var result = await handler.HandleAsync(new GetDemandForecastQuery(5), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
        _log.Entries.Single().Should().BeEquivalentTo(new { Outcome = "Forecast.NotEnoughHistory", HistoryFrom = (DateOnly?)null, Result = (string?)null });
    }

    [Fact]
    public async Task Given_FourDaysAndTheBaseline_When_Forecasting_Then_ReturnsNotEnoughHistoryWithoutAFallback()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), TwoWeeks[^4..]);

        var result = await handler.HandleAsync(new GetDemandForecastQuery(5), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
        _log.Entries.Single().FallbackReason.Should().BeNull();
    }

    [Fact]
    public async Task Given_FourDaysAndAForecasterThatCannotAnswer_When_Forecasting_Then_TheBaselineCannotEitherAndTheFirstReasonIsKept()
    {
        var handler = CreateHandler(new FailingForecaster(), TwoWeeks[^4..]);

        var result = await handler.HandleAsync(new GetDemandForecastQuery(5), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
        _log.Entries.Single().Should().BeEquivalentTo(new { Model = "seasonal-naive", FallbackReason = "Forecast.Test" });
    }

    private GetDemandForecastHandler CreateHandler(IDemandForecaster forecaster, params DemandDay[] days) => new(
        new FakeDemandSeriesSource(days),
        forecaster,
        new SeasonalNaiveForecaster(),
        new WorkingDayCalendar([]),
        TestClock.MondayMorning().ToCanteenClock(),
        Options.Create(new AiOptions()),
        Host,
        _log);

    /// <summary>A forecaster that never answers, to prove the fallback.</summary>
    private sealed class FailingForecaster : IDemandForecaster
    {
        public string Name => "failing";

        public string Mode => "ml";

        public Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps) =>
            Error.BusinessRule("Forecast.Test", "This forecaster never answers.");
    }
}
