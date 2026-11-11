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

    /// <summary>
    /// ML.NET could not run on this machine (its native MKL is x64 only). Never an HTTP answer: the handler falls back to
    /// the baseline and logs this code as the fallback reason (D35).
    /// </summary>
    public static Error ModelUnavailable(string reason) => Error.BusinessRule(
        "Forecast.ModelUnavailable",
        $"The ML model could not run on this machine ({reason}); the baseline answers instead.");
}
