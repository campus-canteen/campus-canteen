using CampusCanteen.Api.Features.Reports.Shared;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

/// <summary>
/// The kitchen's view of one day. <paramref name="PortionsOrdered"/> is the day's demand as the forecast counts it
/// (D6): portions in orders that are placed, picked up or not collected, never cancelled ones.
/// <paramref name="TurnedAway"/> is the portions sold-out dishes turned away (R19): demand the day could not serve.
/// <paramref name="Takings"/> is the day's money (D66). <paramref name="Leftover"/>, <paramref name="Wasted"/> and
/// <paramref name="NoShowValue"/> (RON) are the day's waste (<see cref="Waste"/>).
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
    int Leftover,
    int Wasted,
    decimal NoShowValue,
    IReadOnlyList<GetDailyReportDishResponse> Dishes,
    IReadOnlyList<GetDailyReportSlotResponse> Slots,
    TakingsResponse Takings)
{
    public static GetDailyReportResponse From(DailyReport report, DayTakings takings)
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
            dishes.Sum(dish => dish.Leftover),
            dishes.Sum(dish => dish.Wasted),
            dishes.Sum(dish => dish.NoShowValue),
            dishes,
            report.Slots.Select(slot => new GetDailyReportSlotResponse(slot.Start, slot.End, slot.Capacity, slot.Booked)).ToArray(),
            TakingsResponse.From(takings));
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
    int TurnedAway,
    int Leftover,
    int Wasted,
    decimal NoShowValue)
{
    public static GetDailyReportDishResponse From(DailyReportDish dish)
    {
        ArgumentNullException.ThrowIfNull(dish);
        var ordered = dish.ToCollect + dish.PickedUp + dish.NoShow;
        var leftover = Waste.Leftover(dish.PortionsTotal, ordered);
        return new(
            dish.MenuItemId,
            dish.Name,
            dish.PortionsTotal,
            dish.PortionsLeft,
            ordered,
            dish.ToCollect,
            dish.PickedUp,
            dish.NoShow,
            dish.TurnedAway,
            leftover,
            leftover + dish.NoShow,
            dish.NoShowValue);
    }
}

public sealed record GetDailyReportSlotResponse(TimeOnly Start, TimeOnly End, int Capacity, int Booked);
