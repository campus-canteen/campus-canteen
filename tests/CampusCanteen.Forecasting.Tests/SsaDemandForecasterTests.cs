namespace CampusCanteen.Forecasting.Tests;

/// <summary>
/// SSA on real ML.NET (x64, here and on CI's Linux runner), except the two cases a seam replaces the ML.NET call: the
/// history guard, which must refuse before ML.NET runs (D35), and the native-load failure an x64 machine cannot produce.
/// </summary>
public sealed class SsaDemandForecasterTests
{
    /// <summary>A SYNTHETIC weekly shape, Monday high and Friday low, over 12 working weeks, starting on a Monday.</summary>
    private static readonly int[] Week = [460, 420, 400, 380, 320];

    private static readonly int[] TwelveWeeks = [.. Enumerable.Repeat(Week, 12).SelectMany(days => days)];

    private static readonly int[] TwentyDays = [.. TwelveWeeks.Take(20)];

    private static readonly int[] TwentyOneDays = [.. TwelveWeeks.Take(21)];

    private readonly SsaDemandForecaster _forecaster = new();

    [Fact]
    public void Given_TwelveWeeksOfAWeeklyShape_When_ForecastingAWeek_Then_ItFollowsMondayHighAndFridayLow()
    {
        var forecast = _forecaster.Forecast(TwelveWeeks, 5);

        forecast.Value.Select(step => step.Portions).Should().SatisfyRespectively(
            monday => monday.Should().BeApproximately(460, 15),
            tuesday => tuesday.Should().BeApproximately(420, 15),
            wednesday => wednesday.Should().BeApproximately(400, 15),
            thursday => thursday.Should().BeApproximately(380, 15),
            friday => friday.Should().BeApproximately(320, 15));
    }

    [Fact]
    public void Given_History_When_Forecasting_Then_EveryPointLiesInsideItsInterval()
    {
        var forecast = _forecaster.Forecast(TwelveWeeks, 5);

        forecast.Value.Should().OnlyContain(step => step.Lower <= step.Portions && step.Portions <= step.Upper);
    }

    [Fact]
    public void Given_TheSameHistoryTwice_When_Forecasting_Then_TheAnswersAreTheSame()
    {
        var first = _forecaster.Forecast(TwelveWeeks, 5);

        var second = _forecaster.Forecast(TwelveWeeks, 5);

        second.Value.Should().Equal(first.Value);
    }

    [Fact]
    public void Given_TwentyOneDays_When_Forecasting_Then_SsaAnswersEveryStep()
    {
        var forecast = _forecaster.Forecast(TwentyOneDays, 5);

        forecast.Value.Should().HaveCount(5);
    }

    [Fact]
    public void Given_TwentyDays_When_Forecasting_Then_ReturnsNotEnoughHistoryWithoutCallingMlNet()
    {
        var forecaster = new SsaDemandForecaster((_, _) => throw new InvalidOperationException("ML.NET must not run on 20 days."));

        var forecast = forecaster.Forecast(TwentyDays, 5);

        forecast.Error.Code.Should().Be("Forecast.NotEnoughHistory");
        forecast.Error.Message.Should().Contain("at least 21").And.Contain("there are 20");
    }

    [Fact]
    public void Given_MlNetCannotLoadItsNativeLibrary_When_Forecasting_Then_ReturnsModelUnavailable()
    {
        var forecaster = new SsaDemandForecaster((_, _) => throw new DllNotFoundException("MklImports"));

        var forecast = forecaster.Forecast(TwelveWeeks, 5);

        forecast.Error.Code.Should().Be("Forecast.ModelUnavailable");
        forecast.Error.Message.Should().Contain(nameof(DllNotFoundException));
    }

    [Fact]
    public void Given_TheSsaForecaster_When_AskingItsNames_Then_ItIsSsaWithAWindowOf10InMlMode()
    {
        (_forecaster.Name, _forecaster.Mode).Should().Be(("ssa-w10", "ml"));
    }
}
