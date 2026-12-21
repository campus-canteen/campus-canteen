using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Forecast.GetForecastBacktest;
using CampusCanteen.Forecasting;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Forecast.GetForecastBacktest;

public sealed class GetForecastBacktestHandlerTests
{
    // Mon 19 to Fri 30 Oct 2026; the clock's Monday morning makes Fri 30 Oct the last finished day.
    private static readonly DemandDay[] TwoWeeks =
    [
        new(new DateOnly(2026, 10, 19), 100), new(new DateOnly(2026, 10, 20), 200), new(new DateOnly(2026, 10, 21), 300),
        new(new DateOnly(2026, 10, 22), 400), new(new DateOnly(2026, 10, 23), 500), new(new DateOnly(2026, 10, 26), 150),
        new(new DateOnly(2026, 10, 27), 250), new(new DateOnly(2026, 10, 28), 250), new(new DateOnly(2026, 10, 29), 500),
        new(new DateOnly(2026, 10, 30), 400),
    ];

    [Fact]
    [Trait("Rule", "R10")]
    public async Task Given_TwoWeeks_When_Comparing_Then_EveryCandidatesErrorOverTheWeekAllOfThemForecast()
    {
        var handler = CreateHandler(new FakeDemandForecaster(), [new SeasonalMedianForecaster()], TwoWeeks);

        var result = await handler.HandleAsync(new GetForecastBacktestQuery(6), CancellationToken.None);

        result.Value.Served.Should().Be("fake");
        result.Value.Models.Select(model => (model.Model, model.Mae)).Should().Equal(
            ("fake", 180), ("seasonal-median-3", 70), ("seasonal-naive", 70));
        result.Value.Weeks.Should().ContainSingle();
        result.Value.Weeks[0].WeekOf.Should().Be(new DateOnly(2026, 10, 26));
        result.Value.Weeks[0].Days.Should().Be(5);
        result.Value.Weeks[0].Errors.Select(error => (error.Model, error.Mae)).Should().Equal(
            ("fake", 180), ("seasonal-median-3", 70), ("seasonal-naive", 70));
    }

    [Fact]
    public async Task Given_TheBaselineServed_When_Comparing_Then_ItIsListedOnceAndFirst()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), [new SeasonalMedianForecaster()], TwoWeeks);

        var result = await handler.HandleAsync(new GetForecastBacktestQuery(6), CancellationToken.None);

        result.Value.Served.Should().Be("seasonal-naive");
        result.Value.Models.Select(model => model.Model).Should().Equal("seasonal-naive", "seasonal-median-3");
    }

    [Fact]
    public async Task Given_ACandidateThatNeverAnswers_When_Comparing_Then_ItIsLeftOut()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), [new FailingForecaster()], TwoWeeks);

        var result = await handler.HandleAsync(new GetForecastBacktestQuery(6), CancellationToken.None);

        result.Value.Models.Select(model => model.Model).Should().Equal("seasonal-naive");
    }

    [Fact]
    public async Task Given_TwoMonths_When_ComparingOneWeek_Then_ReturnsTheLastFinishedWeek()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), [], TwoMonths());

        var result = await handler.HandleAsync(new GetForecastBacktestQuery(1), CancellationToken.None);

        result.Value.Weeks.Select(week => week.WeekOf).Should().Equal(new DateOnly(2026, 10, 26));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Given_WeeksOutsideOneToTwenty_When_Comparing_Then_ReturnsInvalidBacktestWeeks(int weeks)
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), [], TwoWeeks);

        var result = await handler.HandleAsync(new GetForecastBacktestQuery(weeks), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.InvalidBacktestWeeks");
    }

    [Fact]
    public async Task Given_NoOrders_When_Comparing_Then_ReturnsNotEnoughHistory()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), []);

        var result = await handler.HandleAsync(new GetForecastBacktestQuery(6), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
    }

    [Fact]
    public async Task Given_OneWeek_When_Comparing_Then_ReturnsNotEnoughHistoryForTwoWeeks()
    {
        var handler = CreateHandler(new SeasonalNaiveForecaster(), [new SeasonalMedianForecaster()], TwoWeeks[^5..]);

        var result = await handler.HandleAsync(new GetForecastBacktestQuery(6), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.NotEnoughHistory");
        result.Error.Message.Should().Contain("at least 10 working days of orders; there are 5");
    }

    // Every working day from Mon 31 Aug to Fri 30 Oct 2026, a different count each weekday.
    private static DemandDay[] TwoMonths() =>
    [
        .. Enumerable.Range(0, 61)
            .Select(offset => new DateOnly(2026, 8, 31).AddDays(offset))
            .Where(date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            .Select(date => new DemandDay(date, 100 + (int)date.DayOfWeek * 20)),
    ];

    private static GetForecastBacktestHandler CreateHandler(
        IDemandForecaster served, IDemandForecaster[] candidates, params DemandDay[] days) => new(
        new FakeDemandSeriesSource(days),
        served,
        new BacktestCandidates(candidates),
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
