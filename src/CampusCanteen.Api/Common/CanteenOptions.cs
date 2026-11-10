using System.ComponentModel.DataAnnotations;

namespace CampusCanteen.Api.Common;

/// <summary>The <c>Canteen</c> section of <c>appsettings.json</c>. Thresholds live here, never as magic numbers (README §5).</summary>
public sealed class CanteenOptions
{
    public const string SectionName = "Canteen";

    /// <summary>IANA time-zone id in which the canteen's dates and cutoffs are evaluated.</summary>
    [Required]
    public string TimeZone { get; init; } = "Europe/Bucharest";

    /// <summary>Local time on a menu's date after which its orders close and the menu is locked (R1, R14).</summary>
    public TimeOnly OrderCutoffLocal { get; init; } = new(10, 0);

    /// <summary>How many orders one page of <c>GetMyOrders</c> holds (UC-08, D27).</summary>
    [Range(1, 100)]
    public int OrdersPageSize { get; init; } = 20;

    /// <summary>Days with no service besides weekends (README §10.3): the forecast's working-day calendar skips them.</summary>
    public IReadOnlyList<DateOnly> Holidays { get; init; } = [];
}
