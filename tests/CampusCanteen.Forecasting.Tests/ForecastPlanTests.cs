namespace CampusCanteen.Forecasting.Tests;

public sealed class ForecastPlanTests
{
    private static readonly WorkingDayCalendar Calendar = new([new DateOnly(2026, 11, 30)]);
    private static readonly DateOnly Tuesday = new(2026, 11, 3);

    [Fact]
    public void Given_TodayBeforeItsCutoff_When_Planning_Then_TheHistoryEndsTheWorkingDayBefore()
    {
        var plan = ForecastPlan.For(Tuesday, todayClosed: false, days: 5, historyWorkingDays: 130, Calendar);

        plan.HistoryTo.Should().Be(new DateOnly(2026, 11, 2));
    }

    [Fact]
    public void Given_TodayAfterItsCutoff_When_Planning_Then_TheHistoryEndsToday()
    {
        var plan = ForecastPlan.For(Tuesday, todayClosed: true, days: 5, historyWorkingDays: 130, Calendar);

        plan.HistoryTo.Should().Be(Tuesday);
    }

    [Fact]
    public void Given_ASaturday_When_Planning_Then_TheHistoryEndsOnFriday()
    {
        var plan = ForecastPlan.For(new DateOnly(2026, 11, 7), todayClosed: true, days: 5, historyWorkingDays: 130, Calendar);

        plan.HistoryTo.Should().Be(new DateOnly(2026, 11, 6));
    }

    [Fact]
    public void Given_TenHistoryWorkingDays_When_Planning_Then_TheHistoryStartsTenWorkingDaysBack()
    {
        var plan = ForecastPlan.For(Tuesday, todayClosed: false, days: 5, historyWorkingDays: 10, Calendar);

        plan.HistoryFrom.Should().Be(new DateOnly(2026, 10, 20));
    }

    [Fact]
    public void Given_FiveDaysFromAThursday_When_Planning_Then_TheTargetsSkipTheWeekendAndTheHoliday()
    {
        var plan = ForecastPlan.For(new DateOnly(2026, 11, 26), todayClosed: false, days: 5, historyWorkingDays: 130, Calendar);

        plan.Targets.Should().Equal(
            new DateOnly(2026, 11, 27), new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 4));
    }

    [Fact]
    public void Given_EmptyDaysAtBothEndsAndOneInside_When_BuildingTheSeries_Then_TheEndsAreDroppedAndTheInsideIsZero()
    {
        var plan = ForecastPlan.For(new DateOnly(2026, 11, 9), todayClosed: false, days: 5, historyWorkingDays: 10, Calendar);
        DemandDay[] totals = [new(new DateOnly(2026, 10, 28), 300), new(new DateOnly(2026, 10, 30), 280), new(new DateOnly(2026, 11, 3), 410)];

        var series = plan.Series(totals, Calendar);

        series.Should().BeEquivalentTo(new DemandSeries(new DateOnly(2026, 10, 28), new DateOnly(2026, 11, 3), [300, 0, 280, 0, 410]));
    }

    [Fact]
    public void Given_NoTotals_When_BuildingTheSeries_Then_ItIsEmptyWithoutDates()
    {
        var plan = ForecastPlan.For(Tuesday, todayClosed: false, days: 5, historyWorkingDays: 10, Calendar);

        var series = plan.Series([], Calendar);

        series.Should().BeEquivalentTo(new DemandSeries(null, null, []));
    }

    [Fact]
    public void Given_ASeriesEndingYesterdayAndTodayUnfinished_When_CountingSteps_Then_TodayIsForecastToo()
    {
        var plan = ForecastPlan.For(Tuesday, todayClosed: false, days: 5, historyWorkingDays: 10, Calendar);
        var series = new DemandSeries(new DateOnly(2026, 10, 30), new DateOnly(2026, 11, 2), [300, 400]);

        var steps = plan.Steps(series, Calendar);

        steps.Should().Be(6);
    }

    [Fact]
    public void Given_NoSeries_When_CountingSteps_Then_TheyAreTheTargets()
    {
        var plan = ForecastPlan.For(Tuesday, todayClosed: false, days: 3, historyWorkingDays: 10, Calendar);

        var steps = plan.Steps(new DemandSeries(null, null, []), Calendar);

        steps.Should().Be(3);
    }
}
