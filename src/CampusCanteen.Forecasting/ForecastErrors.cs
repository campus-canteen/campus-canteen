using CampusCanteen.Domain.Common;

namespace CampusCanteen.Forecasting;

public static class ForecastErrors
{
    public const int MaxDays = 10;

    public const int MinAccuracyDays = 5;

    public const int MaxAccuracyDays = 20;

    public static readonly Error InvalidAccuracyDays = Error.Validation(
        "Forecast.InvalidAccuracyDays",
        $"days must be between {MinAccuracyDays} and {MaxAccuracyDays}.");

    public const int MaxBacktestWeeks = 20;

    public static readonly Error InvalidBacktestWeeks = Error.Validation(
        "Forecast.InvalidBacktestWeeks",
        $"weeks must be between 1 and {MaxBacktestWeeks}.");

    public static readonly Error InvalidDays = Error.Validation(
        "Forecast.InvalidDays", $"days must be between 1 and {MaxDays}.");

    /// <summary>The most days one forecast log download covers, both ends counted (a leap year).</summary>
    public const int MaxLogDays = 366;

    public static readonly Error InvalidLogRange = Error.Validation(
        "Forecast.InvalidLogRange",
        $"from and to are both required (yyyy-MM-dd), from on or before to, and at most {MaxLogDays} days in all.");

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
