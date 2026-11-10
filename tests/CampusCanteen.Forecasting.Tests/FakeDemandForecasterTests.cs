namespace CampusCanteen.Forecasting.Tests;

public sealed class FakeDemandForecasterTests
{
    private readonly FakeDemandForecaster _forecaster = new();

    [Fact]
    public void Given_NoHistory_When_ForecastingThreeSteps_Then_ItIsOneHundredPlusTenPerStepWithinTen()
    {
        var forecast = _forecaster.Forecast([], 3);

        forecast.Value.Should().Equal(new StepForecast(110, 100, 120), new StepForecast(120, 110, 130), new StepForecast(130, 120, 140));
    }

    [Fact]
    public void Given_TheFake_When_AskingItsNames_Then_ItIsTheFakeInFakeMode()
    {
        (_forecaster.Name, _forecaster.Mode).Should().Be(("fake", "fake"));
    }
}
