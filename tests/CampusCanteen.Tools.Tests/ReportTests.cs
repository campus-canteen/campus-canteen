using System.Text.RegularExpressions;

namespace CampusCanteen.Tools.Tests;

/// <summary>
/// Evaluate's <see cref="Report"/> on its own (teacher's review MIN-01, step F7): what it prints for a backtest, read
/// back from the console with every run of spaces folded to one, so the columns' widths do not matter. The console is
/// one for the whole process, so these tests run alone (<see cref="SharedConsole"/>).
/// </summary>
[Collection(SharedConsole.Name)]
public sealed partial class ReportTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly NextMonday = Monday.AddDays(7);

    [Fact]
    public void Given_TheModelBeatingTheBaseline_When_Printing_Then_EveryTableShowsTheMaeAndTheVerdictServesTheModel()
    {
        var ssa = Result("ssa", [Day(Monday, 100, 102), Day(Monday.AddDays(1), 100, 104)]);
        var baseline = Result("seasonal-naive", [Day(Monday, 100, 110), Day(Monday.AddDays(1), 100, 90)]);

        var lines = Printed(ssa, baseline);

        lines.Should().Equal(
            "Week of days ssa MAE seasonal-naive MAE",
            "2026-11-02 2 3.0 10.0",
            "Overall 2 3.0 10.0",
            "",
            "By weekday ssa MAE seasonal-naive MAE",
            "Monday 2.0 10.0",
            "Tuesday 4.0 10.0",
            "Wednesday - -",
            "Thursday - -",
            "Friday - -",
            "",
            "ssa MAE 3.0 vs seasonal-naive MAE 10.0 portions/day: ssa beats the baseline, so it may be served (Ai:Provider = MlNet).");
    }

    [Fact]
    public void Given_TheModelNoBetterThanTheBaseline_When_Printing_Then_TheVerdictKeepsTheBaseline()
    {
        var ssa = Result("ssa", [Day(Monday, 100, 110)]);
        var baseline = Result("seasonal-naive", [Day(Monday, 100, 90)]);

        var lines = Printed(ssa, baseline);

        lines[^1].Should().Be(
            "ssa MAE 10.0 vs seasonal-naive MAE 10.0 portions/day: ssa does not beat the baseline, so the API keeps serving the baseline (Ai:Provider = Baseline).");
    }

    [Fact]
    public void Given_AWeekOneForecasterCouldNotForecast_When_Printing_Then_ThatWeekIsLeftOutForBothAndNamed()
    {
        var ssa = Result("ssa", [Day(Monday, 100, 102)], [new BacktestFailure(NextMonday, ForecastErrors.NotEnoughHistory(20, 21))]);
        var baseline = Result("seasonal-naive", [Day(Monday, 100, 110), Day(NextMonday, 100, 150)]);

        var lines = Printed(ssa, baseline);

        lines.Should().Contain("2026-11-02 1 2.0 10.0")
            .And.Contain("Overall 1 2.0 10.0")
            .And.Contain("Week of 2026-11-09 not forecast by ssa: Forecast.NotEnoughHistory")
            .And.NotContain(line => line.StartsWith("2026-11-09", StringComparison.Ordinal));
        lines[^1].Should().StartWith("ssa MAE 2.0 vs seasonal-naive MAE 10.0");
    }

    [Fact]
    public void Given_TheModelFailingEveryWeek_When_Printing_Then_NoDayIsComparable()
    {
        var ssa = Result("ssa", [], [new BacktestFailure(Monday, ForecastErrors.NotEnoughHistory(5, 21))]);
        var baseline = Result("seasonal-naive", [Day(Monday, 100, 110)]);

        var lines = Printed(ssa, baseline);

        lines.Should().Contain("Overall 0 - -");
        lines[^1].Should().Be("No comparable forecast days for ssa and seasonal-naive.");
    }

    [Fact]
    public void Given_TheModelAndTheBaselineOnDifferentDays_When_Printing_Then_NoDayIsComparable()
    {
        var ssa = Result("ssa", [Day(Monday, 100, 102)]);
        var baseline = Result("seasonal-naive", [Day(Monday.AddDays(1), 100, 110)]);

        var lines = Printed(ssa, baseline);

        lines[^1].Should().Be("No comparable forecast days for ssa and seasonal-naive.");
    }

    [Fact]
    public void Given_TwoModelsAndTheBaseline_When_Printing_Then_EachModelGetsItsOwnVerdictAgainstTheLast()
    {
        var first = Result("ssa-w10", [Day(Monday, 100, 101)]);
        var second = Result("ssa-w7", [Day(Monday, 100, 130)]);
        var baseline = Result("seasonal-naive", [Day(Monday, 100, 110)]);

        var lines = Printed(first, second, baseline);

        lines[0].Should().Be("Week of days ssa-w10 MAE ssa-w7 MAE seasonal-naive MAE");
        lines[^2].Should().StartWith("ssa-w10 MAE 1.0 vs seasonal-naive MAE 10.0").And.Contain("beats the baseline");
        lines[^1].Should().StartWith("ssa-w7 MAE 30.0 vs seasonal-naive MAE 10.0").And.Contain("does not beat the baseline");
    }

    private static Prediction Day(DateOnly date, int actual, int forecast) => new(date, actual, forecast);

    private static BacktestResult Result(string forecaster, Prediction[] predictions, BacktestFailure[]? failures = null) =>
        new(forecaster, predictions, failures ?? []);

    private static string[] Printed(params BacktestResult[] results)
    {
        var original = Console.Out;
        using var output = new StringWriter();
        Console.SetOut(output);
        try
        {
            Report.Print(results);
        }
        finally
        {
            Console.SetOut(original);
        }

        return output.ToString().TrimEnd().ReplaceLineEndings("\n").Split('\n').Select(line => Spaces().Replace(line, " ").Trim()).ToArray();
    }

    [GeneratedRegex(" +")]
    private static partial Regex Spaces();
}

/// <summary>Tests that replace <see cref="Console.Out"/>, which the whole process shares: never run in parallel.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SharedConsole
{
    public const string Name = "Console";
}
