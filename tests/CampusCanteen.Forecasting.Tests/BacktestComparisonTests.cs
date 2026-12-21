using CampusCanteen.Domain.Common;

namespace CampusCanteen.Forecasting.Tests;

public sealed class BacktestComparisonTests
{
    private static readonly DateOnly Week1 = new(2026, 10, 19);
    private static readonly DateOnly Week2 = new(2026, 10, 26);
    private static readonly Error Failed = Error.BusinessRule("Forecast.Test", "No.");

    [Fact]
    public void Given_AWeekOneForecasterMissed_When_Comparing_Then_ThatWeekIsLeftOutForAll()
    {
        BacktestResult[] results =
        [
            new("a", [new(Week1, 10, 12), new(Week2, 10, 14), new(Week2.AddDays(1), 10, 10)], []),
            new("b", [new(Week2, 10, 11), new(Week2.AddDays(1), 10, 7)], [new(Week1, Failed)]),
        ];

        var comparison = BacktestComparison.Of(results);

        comparison.Overall.Should().Equal(new ForecasterError("a", 2), new ForecasterError("b", 2));
        comparison.Weeks.Should().ContainSingle();
        comparison.Weeks[0].Should().BeEquivalentTo(new ComparedWeek(Week2, 2, [new("a", 2), new("b", 2)]));
    }

    [Fact]
    public void Given_WeeksOutOfOrder_When_Comparing_Then_TheyComeOldestFirst()
    {
        BacktestResult[] results = [new("a", [new(Week2, 10, 10), new(Week1, 10, 13)], [])];

        var comparison = BacktestComparison.Of(results);

        comparison.Weeks.Select(week => (week.WeekOf, week.Errors[0].Mae)).Should().Equal((Week1, 3.0), (Week2, 0.0));
    }

    [Fact]
    public void Given_AForecasterThatAnsweredNothing_When_Comparing_Then_ItIsLeftOutAndItsFailuresIgnored()
    {
        BacktestResult[] results =
        [
            new("a", [new(Week1, 10, 12)], []),
            new("never", [], [new(Week1, Failed)]),
        ];

        var comparison = BacktestComparison.Of(results);

        comparison.Overall.Select(error => error.Forecaster).Should().Equal("a");
        comparison.Weeks.Select(week => week.WeekOf).Should().Equal(Week1);
    }

    [Fact]
    public void Given_NoWeekEveryoneForecast_When_Comparing_Then_ItIsEmpty()
    {
        BacktestResult[] results =
        [
            new("a", [new(Week1, 10, 12)], [new(Week2, Failed)]),
            new("b", [new(Week2, 10, 12)], [new(Week1, Failed)]),
        ];

        var comparison = BacktestComparison.Of(results);

        (comparison.Overall.Count, comparison.Weeks.Count).Should().Be((0, 0));
    }
}
