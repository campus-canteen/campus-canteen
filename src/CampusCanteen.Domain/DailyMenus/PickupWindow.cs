namespace CampusCanteen.Domain.DailyMenus;

public sealed record PickupWindow
{
    public TimeOnly Start { get; }
    public TimeOnly End { get; }

    private PickupWindow(TimeOnly start, TimeOnly end)
    {
        Start = start;
        End = end;
    }

    public static Result<PickupWindow> Create(TimeOnly start, TimeOnly end) =>
        start < end
            ? new PickupWindow(start, end)
            : Error.Validation("PickupWindow.Invalid", "Pickup window start must be before its end.");
}
