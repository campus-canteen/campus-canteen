using CampusCanteen.Domain.Common;

namespace CampusCanteen.Forecasting.Tests;

public sealed class ForecastErrorsTests
{
    [Fact]
    public void Given_InvalidDays_When_Reading_Then_ItIsAValidationErrorNamingTheRange()
    {
        var error = ForecastErrors.InvalidDays;

        (error.Code, error.Type).Should().Be(("Forecast.InvalidDays", ErrorType.Validation));
        error.Message.Should().Contain("1 and 10");
    }

    [Fact]
    public void Given_InvalidAccuracyDays_When_Reading_Then_ItIsAValidationErrorNamingTheRange()
    {
        var error = ForecastErrors.InvalidAccuracyDays;

        (error.Code, error.Type).Should().Be(("Forecast.InvalidAccuracyDays", ErrorType.Validation));
        error.Message.Should().Contain("5 and 20");
    }

    [Fact]
    public void Given_InvalidBacktestWeeks_When_Reading_Then_ItIsAValidationErrorNamingTheRange()
    {
        var error = ForecastErrors.InvalidBacktestWeeks;

        (error.Code, error.Type).Should().Be(("Forecast.InvalidBacktestWeeks", ErrorType.Validation));
        error.Message.Should().Contain("1 and 20");
    }

    [Fact]
    public void Given_InvalidLogRange_When_Reading_Then_ItIsAValidationErrorNamingTheLongestRange()
    {
        var error = ForecastErrors.InvalidLogRange;

        (error.Code, error.Type).Should().Be(("Forecast.InvalidLogRange", ErrorType.Validation));
        error.Message.Should().Contain("366 days");
    }

    [Fact]
    public void Given_ModelUnavailable_When_Reading_Then_ItNamesTheReasonAndTheBaseline()
    {
        var error = ForecastErrors.ModelUnavailable("DllNotFoundException");

        error.Code.Should().Be("Forecast.ModelUnavailable");
        error.Message.Should().Contain("DllNotFoundException").And.Contain("baseline");
    }
}
