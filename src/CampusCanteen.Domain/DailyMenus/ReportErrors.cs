namespace CampusCanteen.Domain.DailyMenus;

/// <summary>Error codes for period reporting (README §7).</summary>
public static class ReportErrors
{
    /// <summary>Maximum number of inclusive canteen-local days allowed in a period report.</summary>
    public const int MaxPeriodDays = 92;

    public static Error PeriodRequired =>
        Error.Validation("Report.PeriodRequired", "Both 'from' and 'to' dates are required.");

    public static Error InvalidPeriod =>
        Error.Validation("Report.InvalidPeriod", "'from' must not be after 'to'.");

    public static Error PeriodTooLong =>
        Error.Validation("Report.PeriodTooLong", $"The period cannot exceed {MaxPeriodDays} days.");
}
