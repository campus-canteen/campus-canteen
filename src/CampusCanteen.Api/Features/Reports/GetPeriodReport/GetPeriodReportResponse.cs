using CampusCanteen.Api.Features.Reports.Shared;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Reports.GetPeriodReport;

/// <summary>
/// The kitchen's view over an inclusive canteen-local period. <c>Ordered</c> counts portions in orders that are not
/// cancelled (D6); <c>TurnedAway</c> counts portions sold-out dishes turned away (R19). Each dish's <c>Ratings</c> and
/// <c>ThumbsUp</c> count the students' ratings (R31) on orders of the period; <c>LikedShare</c> is <c>null</c> with none,
/// never 0 (D65). Each day's <c>Takings</c> is its money (D66), a day with none all zeros; the totals' are their sum.
/// Each day, dish and the totals give their waste (<see cref="Waste"/>): <c>Leftover</c>, <c>Wasted</c> and
/// <c>NoShowValue</c> (RON), and the totals the <c>WasteRate</c>.
/// </summary>
public sealed record GetPeriodReportResponse(
    DateOnly From,
    DateOnly To,
    GetPeriodReportTotalsResponse Totals,
    IReadOnlyList<GetPeriodReportDayResponse> Days,
    IReadOnlyList<GetPeriodReportDishResponse> Dishes)
{
    public static GetPeriodReportResponse FromReport(DateOnly from, DateOnly to, PeriodReport report, IReadOnlyList<DayTakings> takings)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(takings);

        var money = takings.ToDictionary(day => day.Date);
        var days = report.Days
            .Select(day => GetPeriodReportDayResponse.From(day, money.GetValueOrDefault(day.Date) ?? DayTakings.None(day.Date)))
            .ToArray();
        var dishes = report.Dishes.Select(GetPeriodReportDishResponse.From).ToArray();

        var pickedUp = days.Sum(day => day.PickedUp);
        var noShow = days.Sum(day => day.NoShow);
        var completed = pickedUp + noShow;
        var noShowRate = completed == 0 ? 0d : Math.Round((double)noShow / completed, 4);

        var cooked = days.Sum(day => day.Cooked);
        var wasted = days.Sum(day => day.Wasted);

        var totals = new GetPeriodReportTotalsResponse(
            days.Length,
            cooked,
            days.Sum(day => day.Ordered),
            pickedUp,
            noShow,
            days.Sum(day => day.TurnedAway),
            noShowRate,
            days.Sum(day => day.Leftover),
            wasted,
            Waste.Rate(wasted, cooked),
            days.Sum(day => day.NoShowValue),
            TakingsResponse.Sum(days.Select(day => day.Takings)));

        return new(from, to, totals, days, dishes);
    }
}

public sealed record GetPeriodReportTotalsResponse(
    int DaysWithMenu,
    int Cooked,
    int Ordered,
    int PickedUp,
    int NoShow,
    int TurnedAway,
    double NoShowRate,
    int Leftover,
    int Wasted,
    double WasteRate,
    decimal NoShowValue,
    TakingsResponse Takings);

public sealed record GetPeriodReportDayResponse(
    DateOnly Date,
    int Cooked,
    int Ordered,
    int PickedUp,
    int NoShow,
    int TurnedAway,
    int Leftover,
    int Wasted,
    decimal NoShowValue,
    TakingsResponse Takings)
{
    public static GetPeriodReportDayResponse From(PeriodReportDay day, DayTakings takings)
    {
        ArgumentNullException.ThrowIfNull(day);
        var leftover = Waste.Leftover(day.Cooked, day.Ordered);
        return new(
            day.Date,
            day.Cooked,
            day.Ordered,
            day.PickedUp,
            day.NoShow,
            day.TurnedAway,
            leftover,
            leftover + day.NoShow,
            day.NoShowValue,
            TakingsResponse.From(takings));
    }
}

public sealed record GetPeriodReportDishResponse(
    Guid MenuItemId,
    string? Name,
    string? Category,
    int DaysOnMenu,
    int Cooked,
    int Ordered,
    int PickedUp,
    int NoShow,
    int TurnedAway,
    int ThumbsUp,
    int Ratings,
    double? LikedShare,
    int Leftover,
    int Wasted,
    decimal NoShowValue)
{
    public static GetPeriodReportDishResponse From(PeriodReportDish dish)
    {
        ArgumentNullException.ThrowIfNull(dish);
        var leftover = Waste.Leftover(dish.Cooked, dish.Ordered);
        return new(
            dish.MenuItemId,
            dish.Name,
            dish.Category,
            dish.DaysOnMenu,
            dish.Cooked,
            dish.Ordered,
            dish.PickedUp,
            dish.NoShow,
            dish.TurnedAway,
            dish.ThumbsUp,
            dish.Ratings,
            dish.Ratings == 0 ? null : Math.Round((double)dish.ThumbsUp / dish.Ratings, 4),
            leftover,
            leftover + dish.NoShow,
            dish.NoShowValue);
    }
}
