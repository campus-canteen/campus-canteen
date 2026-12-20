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

    /// <summary>Local time the first pickup window opens (D3): the publisher's default slots start here.</summary>
    public TimeOnly PickupStartLocal { get; init; } = new(12, 0);

    /// <summary>Local time the last pickup window closes (D3).</summary>
    public TimeOnly PickupEndLocal { get; init; } = new(15, 0);

    /// <summary>Length of one pickup window in minutes (R3, D3); the pickup hours hold a whole number of them.</summary>
    [Range(1, 180)]
    public int PickupWindowMinutes { get; init; } = 15;

    /// <summary>The default capacity of a pickup window, N in R3 (D3). A menu may publish other capacities.</summary>
    [Range(1, 1000)]
    public int MaxOrdersPerWindow { get; init; } = 20;

    /// <summary>
    /// R29 (D61): the share of a dish's cooked portions one order may hold, in percent; at least one portion is always allowed.
    /// </summary>
    [Range(1, 100)]
    public int MaxShareOfDishPercent { get; init; } = 20;

    /// <summary>
    /// Whether the pickup hours run forwards and hold a whole number of windows, so the default slots tile them exactly
    /// (validated at startup, Program.cs).
    /// </summary>
    public bool HasWholePickupWindows()
    {
        var minutes = (PickupEndLocal - PickupStartLocal).TotalMinutes;
        return PickupEndLocal > PickupStartLocal && PickupWindowMinutes > 0 && minutes % PickupWindowMinutes == 0;
    }

    /// <summary>R30 (D62): wrong sign-ins for one email within <see cref="SignInLockMinutes"/> that lock its sign-in.</summary>
    [Range(1, 100)]
    public int SignInFailuresPerEmail { get; init; } = 5;

    /// <summary>R30 (D62): wrong sign-ins from one client address within <see cref="SignInLockMinutes"/> that lock it.</summary>
    [Range(1, 10_000)]
    public int SignInFailuresPerAddress { get; init; } = 50;

    /// <summary>R30 (D62): the window the wrong sign-ins are counted in, and so how long a lock lasts at most.</summary>
    [Range(1, 1440)]
    public int SignInLockMinutes { get; init; } = 15;

    /// <summary>How many orders one page of <c>GetMyOrders</c> holds (UC-08, D27).</summary>
    [Range(1, 100)]
    public int OrdersPageSize { get; init; } = 20;

    /// <summary>How many ledger entries one page of <c>GetMyWallet</c> holds (D66).</summary>
    [Range(1, 100)]
    public int WalletEntriesPageSize { get; init; } = 20;

    /// <summary>How many students one page of the administrator's <c>GetStudentAccounts</c> holds (D68).</summary>
    [Range(1, 100)]
    public int StudentAccountsPageSize { get; init; } = 20;

    /// <summary>How many notifications one page of <c>GetMyNotifications</c> holds (D70).</summary>
    [Range(1, 100)]
    public int NotificationsPageSize { get; init; } = 20;

    /// <summary>How many entries one page of <c>GetAuditLog</c> holds (R45).</summary>
    [Range(1, 100)]
    public int AuditLogPageSize { get; init; } = 50;

    /// <summary>Days with no service besides weekends (README §10.3): the forecast's working-day calendar skips them.</summary>
    public IReadOnlyList<DateOnly> Holidays { get; init; } = [];
}
