using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Forecast.GetForecastAccuracy;
using CampusCanteen.Forecasting;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Forecast.GetForecastAccuracy;

public sealed class GetForecastAccuracyHandlerTests
{
    private static readonly DemandDay[] TwoWeeks =
    [
        new(new DateOnly(2026, 10, 19), 100), new(new DateOnly(2026, 10, 20), 200), new(new DateOnly(2026, 10, 21), 300),
        new(new DateOnly(2026, 10, 22), 400), new(new DateOnly(2026, 10, 23), 500), new(new DateOnly(2026, 10, 26), 150),
        new(new DateOnly(2026, 10, 27), 250), new(new DateOnly(2026, 10, 28), 250), new(new DateOnly(2026, 10, 29), 500),
        new(new DateOnly(2026, 10, 30), 400),
    ];

    [Fact]
    [Trait("Rule", "R10")]
    public async Task Given_TwoWeeks_When_EvaluatingFiveDays_Then_ReturnsOneDayAheadMetricsForBothForecasters()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), TwoWeeks);

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Value.Model.Should().Be("seasonal-naive");
        result.Value.ForecastMae.Should().Be(70);
        result.Value.ForecastMape.Should().BeApproximately(71.0 / 3, 0.0001);
        result.Value.BaselineMae.Should().Be(70);
        result.Value.BaselineMape.Should().BeApproximately(71.0 / 3, 0.0001);
        result.Value.Days.Select(day => (day.Date, day.Ordered, day.Forecast, day.Baseline)).Should().Equal(
            (new DateOnly(2026, 10, 26), 150, 100, 100),
            (new DateOnly(2026, 10, 27), 250, 200, 200),
            (new DateOnly(2026, 10, 28), 250, 300, 300),
            (new DateOnly(2026, 10, 29), 500, 400, 400),
            (new DateOnly(2026, 10, 30), 400, 500, 500));
    }

    [Fact]
    public async Task Given_AnUnorderedDayInsideHistory_When_Evaluating_Then_TreatsItAsZero()
    {
        var historyWithoutThursday = TwoWeeks.Where(day => day.Date != new DateOnly(2026, 10, 22)).ToArray();
        var handler = CreateHandler(new SeasonalNaiveForecaster(), historyWithoutThursday);

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Value.Days.Select(day => (day.Ordered, day.Baseline)).Should().Equal(
            (150, 100), (250, 200), (250, 300), (500, 0), (400, 500));
    }

    [Fact]
    public async Task Given_APrimaryThatCannotAnswer_When_Evaluating_Then_TheBaselineAnswers()
    {
        var handler = CreateHandler(new FailingForecaster(), TwoWeeks);

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Value.Model.Should().Be("seasonal-naive");
        result.Value.Days.Select(day => day.Forecast).Should().Equal(100, 200, 300, 400, 500);
        result.Value.Days.Select(day => day.Baseline).Should().Equal(100, 200, 300, 400, 500);
    }

    [Fact]
    public async Task Given_APrimaryThatCanAnswer_When_Evaluating_Then_ReturnsItsRowsBesideTheBaseline()
    {
        var handler = CreateHandler(new FakeDemandForecaster(), TwoWeeks);

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Value.Model.Should().Be("fake");
        result.Value.Days.Select(day => day.Forecast).Should().Equal(110, 110, 110, 110, 110);
        result.Value.Days.Select(day => day.Baseline).Should().Equal(100, 200, 300, 400, 500);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(21)]
    public async Task Given_DaysOutsideFiveToTwenty_When_Evaluating_Then_ReturnsInvalidAccuracyDaysWithoutReading(int days)
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster());

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(days), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.InvalidAccuracyDays");
    }

    [Fact]
    public async Task Given_NoOrders_When_Evaluating_Then_ReturnsNotEnoughHistory()
    {
        var handler = CreateHandler(new FakeDemandForecaster());

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
    }

    [Fact]
    public async Task Given_FewerOrderedDaysThanRequested_When_Evaluating_Then_ReturnsNotEnoughHistory()
    {
        var handler = CreateHandler(new FakeDemandForecaster(), TwoWeeks[^4..]);

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
    }

    [Fact]
    public async Task Given_InsufficientBaselineHistory_When_EvaluatingWithAnotherForecaster_Then_ReturnsNotEnoughHistory()
    {
        var handler = CreateHandler(new FakeDemandForecaster(), TwoWeeks[^5..]);

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
    }

    [Fact]
    public async Task Given_OneWeekAndTheBaseline_When_Evaluating_Then_ReturnsNotEnoughHistory()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), TwoWeeks[^5..]);

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
    }

    [Fact]
    public async Task Given_OneWeekAndAPrimaryThatCannotAnswer_When_Evaluating_Then_ReturnsBaselineHistoryError()
    {
        var handler = CreateHandler(new FailingForecaster(), TwoWeeks[^5..]);

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
    }

    [Fact]
    public async Task Given_TwoMonthsOfHistory_When_EvaluatingTwentyDays_Then_ReturnsTwentyRows()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), TwoMonths());

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(20), CancellationToken.None);

        result.Value.Days.Should().HaveCount(20);
    }

    [Fact]
    public async Task Given_AWorkingDayNobodyOrdered_When_Evaluating_Then_LeavesItOutOfTheDaysEvaluated()
    {
        var without28 = TwoMonths().Where(day => day.Date != new DateOnly(2026, 10, 28)).ToArray();
        var handler = CreateHandler(new SeasonalNaiveForecaster(), without28);

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Value.Days.Select(day => day.Date).Should().Equal(
            new DateOnly(2026, 10, 23), new DateOnly(2026, 10, 26), new DateOnly(2026, 10, 27), new DateOnly(2026, 10, 29), new DateOnly(2026, 10, 30));
    }

    [Fact]
    public async Task Given_FewerOrderedDaysThanRequestedInALongSeries_When_Evaluating_Then_ReturnsNotEnoughHistory()
    {
        DemandDay[] fourOrderedDays =
        [
            new(new DateOnly(2026, 10, 19), 100), new(new DateOnly(2026, 10, 26), 150),
            new(new DateOnly(2026, 10, 27), 250), new(new DateOnly(2026, 10, 30), 400),
        ];
        var handler = CreateHandler(new SeasonalNaiveForecaster(), fourOrderedDays);

        var result = await handler.HandleAsync(new GetForecastAccuracyQuery(5), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
        result.Error.Message.Should().Contain("at least 5 working days of orders; there are 4");
    }

    // Every working day from Mon 31 Aug to Fri 30 Oct 2026, a different count each weekday.
    private static DemandDay[] TwoMonths() =>
    [
        .. Enumerable.Range(0, 61)
            .Select(offset => new DateOnly(2026, 8, 31).AddDays(offset))
            .Where(date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            .Select(date => new DemandDay(date, 100 + (int)date.DayOfWeek * 20)),
    ];

    private static GetForecastAccuracyHandler CreateHandler(IDemandForecaster forecaster, params DemandDay[] days) => new(
        new FakeDemandSeriesSource(days),
        forecaster,
        new SeasonalNaiveForecaster(),
        new WorkingDayCalendar([]),
        TestClock.MondayMorning().ToCanteenClock(),
        Options.Create(new AiOptions()));

    private sealed class FailingForecaster : IDemandForecaster
    {
        public string Name => "failing";

        public string Mode => "ml";

        public Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps) =>
            Error.BusinessRule("Forecast.Test", "This forecaster cannot answer.");
    }
}
