namespace CampusCanteen.Domain.Audit;

public static class AuditErrors
{
    /// <summary>The longest period one read or export covers, both days included (R45).</summary>
    public const int MaxPeriodDays = 366;

    /// <summary>A missing, reversed or too long period (routes 67 and 68).</summary>
    public static Error InvalidPeriod => Error.Validation(
        "Audit.InvalidPeriod", $"Give 'from' and 'to' (yyyy-MM-dd), 'from' not after 'to', at most {MaxPeriodDays} days.");

    public static Error InvalidPage => Error.Validation("Audit.InvalidPage", "The page must be 1 or more.");
}
