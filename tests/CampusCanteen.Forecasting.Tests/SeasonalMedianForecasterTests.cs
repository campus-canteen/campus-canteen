namespace CampusCanteen.Forecasting.Tests;

public sealed class SeasonalMedianForecasterTests
{
    // Three weeks, Monday to Friday; the middle week is a dip.
    private static readonly int[] ThreeWeeks = [500, 450, 420, 400, 300, 250, 220, 210, 200, 150, 510, 460, 430, 410, 320];

    [Fact]
    public void Given_ThreeWeeksWithADip_When_ForecastingSevenSteps_Then_EachIsTheMedianOfItsWeekdayAndTheDipIsIgnored()
    {
        var forecaster = new SeasonalMedianForecaster(3);

        var forecast = forecaster.Forecast(ThreeWeeks, 7);

        forecast.Value.Select(step => step.Portions).Should().Equal(500, 450, 420, 400, 300, 500, 450);
    }

    [Fact]
    public void Given_ThreeWeeks_When_Forecasting_Then_TheIntervalIsTheLowestAndHighestOfTheWeekday()
    {
        var forecaster = new SeasonalMedianForecaster(3);

        var forecast = forecaster.Forecast(ThreeWeeks, 1);

        forecast.Value.Should().Equal(new StepForecast(500, 250, 510));
    }

    [Fact]
    public void Given_AnEvenNumberOfWeeks_When_Forecasting_Then_TheMedianIsTheMeanOfTheMiddleTwo()
    {
        var forecaster = new SeasonalMedianForecaster(2);

        var forecast = forecaster.Forecast(ThreeWeeks, 1);

        forecast.Value.Should().Equal(new StepForecast(380, 250, 510));
    }

    [Fact]
    public void Given_FewerWeeksThanItLooksBack_When_Forecasting_Then_ItTakesTheWeeksThereAre()
    {
        var forecaster = new SeasonalMedianForecaster(4);

        var forecast = forecaster.Forecast([500, 450, 420, 400, 300, 9], 2);

        forecast.Value.Should().Equal(new StepForecast(450, 450, 450), new StepForecast(420, 420, 420));
    }

    [Fact]
    public void Given_FourDays_When_Forecasting_Then_ReturnsNotEnoughHistory()
    {
        var forecast = new SeasonalMedianForecaster().Forecast([1, 2, 3, 4], 5);

        forecast.Error.Code.Should().Be("Forecast.NotEnoughHistory");
        forecast.Error.Message.Should().Contain("at least 5").And.Contain("there are 4");
    }

    [Fact]
    public void Given_TheDefault_When_AskingItsNames_Then_ItLooksBackThreeWeeksInSeasonalMode()
    {
        var forecaster = new SeasonalMedianForecaster();

        (forecaster.Weeks, forecaster.Name, forecaster.Mode).Should().Be((3, "seasonal-median-3", "seasonal"));
    }

    [Fact]
    public void Given_NoWeeks_When_Creating_Then_Throws()
    {
        var create = () => new SeasonalMedianForecaster(0);

        create.Should().Throw<ArgumentOutOfRangeException>();
    }
}
