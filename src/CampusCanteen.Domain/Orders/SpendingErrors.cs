namespace CampusCanteen.Domain.Orders;

/// <summary>Error codes for the student's spending (README §7).</summary>
public static class SpendingErrors
{
    /// <summary>Maximum number of inclusive canteen-local days allowed in a spending period: a leap year, 1 Jan to 31 Dec.</summary>
    public const int MaxPeriodDays = 366;

    public static Error PeriodRequired =>
        Error.Validation("Spending.PeriodRequired", "Both 'from' and 'to' dates are required.");

    public static Error InvalidPeriod =>
        Error.Validation("Spending.InvalidPeriod", "'from' must not be after 'to'.");

    /// <summary>The limit is the message's first number: the UI reads it from there.</summary>
    public static Error PeriodTooLong =>
        Error.Validation("Spending.PeriodTooLong", $"The period cannot exceed {MaxPeriodDays} days.");
}
