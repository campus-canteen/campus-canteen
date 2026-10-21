using System.ComponentModel.DataAnnotations;

namespace CampusCanteen.Api.Common;

/// <summary>The <c>Canteen</c> section of <c>appsettings.json</c>. Thresholds live here, never as magic numbers (README §5).</summary>
public sealed class CanteenOptions
{
    public const string SectionName = "Canteen";

    /// <summary>IANA time-zone id in which the canteen's dates and cutoffs are evaluated.</summary>
    [Required]
    public string TimeZone { get; init; } = "Europe/Bucharest";
}
