namespace CampusCanteen.Forecasting.Tests;

public sealed class SeasonalNaiveForecasterTests
{
    private static readonly int[] TwoWeeks = [500, 450, 420, 400, 300, 510, 460, 430, 410, 320];

    private readonly SeasonalNaiveForecaster _forecaster = new();

    [Fact]
    public void Given_TwoWeeks_When_ForecastingSevenSteps_Then_EachRepeatsTheSameWeekdayOfTheLastWeek()
    {
        var forecast = _forecaster.Forecast(TwoWeeks, 7);

        forecast.Value.Select(step => step.Portions).Should().Equal(510, 460, 430, 410, 320, 510, 460);
    }

    [Fact]
    public void Given_History_When_Forecasting_Then_TheIntervalIsThePointItself()
    {
        var forecast = _forecaster.Forecast(TwoWeeks, 1);

        forecast.Value.Should().Equal(new StepForecast(510, 510, 510));
    }

    [Fact]
    public void Given_FourDays_When_Forecasting_Then_ReturnsNotEnoughHistory()
    {
        var forecast = _forecaster.Forecast([1, 2, 3, 4], 5);

        forecast.Error.Code.Should().Be("Forecast.NotEnoughHistory");
        forecast.Error.Message.Should().Contain("at least 5").And.Contain("there are 4");
    }

    [Fact]
    public void Given_TheBaseline_When_AskingItsNames_Then_ItIsTheSeasonalNaiveInBaselineMode()
    {
        (_forecaster.Name, _forecaster.Mode).Should().Be(("seasonal-naive", "baseline"));
    }
}
