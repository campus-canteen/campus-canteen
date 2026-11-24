using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

/// <summary>
/// The kitchen's view of one day. <paramref name="PortionsOrdered"/> is the day's demand as the forecast counts it
/// (D6): portions in orders that are placed, picked up or not collected, never cancelled ones.
/// <paramref name="TurnedAway"/> is the portions sold-out dishes turned away (R19): demand the day could not serve.
/// </summary>
public sealed record GetDailyReportResponse(
    Guid MenuId,
    DateOnly Date,
    int PortionsTotal,
    int PortionsOrdered,
    int ToCollect,
    int PickedUp,
    int NoShow,
    int TurnedAway,
    IReadOnlyList<GetDailyReportDishResponse> Dishes,
    IReadOnlyList<GetDailyReportSlotResponse> Slots)
{
    public static GetDailyReportResponse From(DailyReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var dishes = report.Dishes.Select(GetDailyReportDishResponse.From).ToArray();
        return new(
            report.MenuId,
            report.Date,
            dishes.Sum(dish => dish.PortionsTotal),
            dishes.Sum(dish => dish.PortionsOrdered),
            dishes.Sum(dish => dish.ToCollect),
            dishes.Sum(dish => dish.PickedUp),
            dishes.Sum(dish => dish.NoShow),
            dishes.Sum(dish => dish.TurnedAway),
            dishes,
            report.Slots.Select(slot => new GetDailyReportSlotResponse(slot.Start, slot.End, slot.Capacity, slot.Booked)).ToArray());
    }
}

public sealed record GetDailyReportDishResponse(
    Guid MenuItemId,
    string? Name,
    int PortionsTotal,
    int PortionsLeft,
    int PortionsOrdered,
    int ToCollect,
    int PickedUp,
    int NoShow,
    int TurnedAway)
{
    public static GetDailyReportDishResponse From(DailyReportDish dish)
    {
        ArgumentNullException.ThrowIfNull(dish);
        return new(
            dish.MenuItemId,
            dish.Name,
            dish.PortionsTotal,
            dish.PortionsLeft,
            dish.ToCollect + dish.PickedUp + dish.NoShow,
            dish.ToCollect,
            dish.PickedUp,
            dish.NoShow,
            dish.TurnedAway);
    }
}

public sealed record GetDailyReportSlotResponse(TimeOnly Start, TimeOnly End, int Capacity, int Booked);
