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
}
