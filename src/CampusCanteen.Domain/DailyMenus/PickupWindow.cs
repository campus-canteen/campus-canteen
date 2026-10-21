namespace CampusCanteen.Domain.DailyMenus;

/// <summary>A pickup interval <c>[Start, End)</c> in canteen local time.</summary>
public sealed record PickupWindow
{
    private PickupWindow(TimeOnly start, TimeOnly end)
    {
        Start = start;
        End = end;
    }

    public TimeOnly Start { get; }

    public TimeOnly End { get; }

    public static Result<PickupWindow> Create(TimeOnly start, TimeOnly end) =>
        start < end
            ? new PickupWindow(start, end)
            : DailyMenuErrors.InvalidWindow;
}
