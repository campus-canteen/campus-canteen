using CampusCanteen.Domain.Common;

namespace CampusCanteen.Forecasting;

public static class ForecastErrors
{
    public const int MaxDays = 10;

    public static readonly Error InvalidDays = Error.Validation(
        "Forecast.InvalidDays", $"days must be between 1 and {MaxDays}.");

    public static Error NotEnoughHistory(int have, int need) => Error.BusinessRule(
        "Forecast.NotEnoughHistory",
        $"The forecast needs at least {need} working days of orders; there are {have}.");
}
