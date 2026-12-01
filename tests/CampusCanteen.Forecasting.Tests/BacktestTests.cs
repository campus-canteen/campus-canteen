using CampusCanteen.Domain.Common;
using CampusCanteen.Forecasting;

namespace CampusCanteen.Forecasting.Tests;

public sealed class BacktestTests
{
    private static readonly DateOnly[] TwoWeeks =
    [
        new(2026, 10, 19), new(2026, 10, 20), new(2026, 10, 21), new(2026, 10, 22), new(2026, 10, 23),
        new(2026, 10, 26), new(2026, 10, 27), new(2026, 10, 28), new(2026, 10, 29), new(2026, 10, 30),
    ];

    [Fact]
    public void Given_WeeklyPeriods_When_Backtesting_Then_PreservesTheEvaluateRollingOrigin()
    {
        var result = Backtest.Run(TwoWeeks, [10, 20, 30, 40, 50, 15, 25, 35, 45, 55], 1, new SeasonalNaiveForecaster());

        result.Forecaster.Should().Be("seasonal-naive");
        result.Predictions.Select(prediction => (prediction.Date, prediction.Actual, prediction.Forecast)).Should().Equal(
            (new DateOnly(2026, 10, 26), 15, 10),
            (new DateOnly(2026, 10, 27), 25, 20),
            (new DateOnly(2026, 10, 28), 35, 30),
            (new DateOnly(2026, 10, 29), 45, 40),
            (new DateOnly(2026, 10, 30), 55, 50));
        result.Failures.Should().BeEmpty();
    }

    [Fact]
    public void Given_IndividualDays_When_Backtesting_Then_MaeIncludesZeroOrdersButMapeExcludesThem()
    {
        var result = Backtest.Run(
            TwoWeeks,
            [10, 20, 30, 40, 50, 20, 0, 40, 0, 0],
            [
                new BacktestPeriod(new DateOnly(2026, 10, 26), new DateOnly(2026, 10, 26)),
                new BacktestPeriod(new DateOnly(2026, 10, 27), new DateOnly(2026, 10, 27)),
                new BacktestPeriod(new DateOnly(2026, 10, 28), new DateOnly(2026, 10, 28)),
            ],
            new HistoryCountForecaster());

        result.Predictions.Select(prediction => (prediction.Actual, prediction.Forecast)).Should().Equal((20, 10), (0, 20), (40, 30));
        result.Mae.Should().BeApproximately(40.0 / 3, 0.0001);
        result.Mape.Should().Be(37.5);
    }

    [Fact]
    public void Given_FractionalAndNegativeForecasts_When_Backtesting_Then_RoundsUpAndClipsAtZero()
    {
        var result = Backtest.Run(
            TwoWeeks,
            [10, 20, 30, 40, 50, 10, 20, 30, 40, 50],
            [new BacktestPeriod(new DateOnly(2026, 10, 26), new DateOnly(2026, 10, 27))],
            new FixedForecaster(new StepForecast(-1.1f, -2, 1), new StepForecast(14.1f, 10, 20)));

        result.Predictions.Select(prediction => prediction.Forecast).Should().Equal(0, 15);
    }

    [Fact]
    public void Given_InsufficientHistory_When_Backtesting_Then_RecordsTheForecastError()
    {
        var result = Backtest.Run(
            TwoWeeks,
            [10, 20, 30, 40, 50, 10, 20, 30, 40, 50],
            [new BacktestPeriod(new DateOnly(2026, 10, 19), new DateOnly(2026, 10, 19))],
            new SeasonalNaiveForecaster());

        result.Failures.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new BacktestFailure(new DateOnly(2026, 10, 19), ForecastErrors.NotEnoughHistory(0, 5)));
        result.Predictions.Should().BeEmpty();
    }

    [Fact]
    public void Given_PeriodWithoutWorkingDays_When_Backtesting_Then_ReturnsNoPredictionsOrFailures()
    {
        var result = Backtest.Run(
            TwoWeeks,
            [10, 20, 30, 40, 50, 10, 20, 30, 40, 50],
            [new BacktestPeriod(new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 2))],
            new SeasonalNaiveForecaster());

        result.Predictions.Should().BeEmpty();
        result.Failures.Should().BeEmpty();
        double.IsNaN(result.Mae).Should().BeTrue();
        result.Mape.Should().Be(0);
    }

    private sealed class HistoryCountForecaster : IDemandForecaster
    {
        public string Name => "history-count";

        public string Mode => "fake";

        public Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps) =>
            Enumerable.Repeat(new StepForecast(10 * (history.Count - 4), 0, 0), steps).ToArray();
    }

    private sealed class FixedForecaster(params StepForecast[] forecasts) : IDemandForecaster
    {
        public string Name => "fixed";

        public string Mode => "fake";

        public Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps) => forecasts[..steps];
    }
}
