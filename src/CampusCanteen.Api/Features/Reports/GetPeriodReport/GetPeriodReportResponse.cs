using CampusCanteen.Api.Features.Reports.Shared;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Reports.GetPeriodReport;

/// <summary>
/// The kitchen's view over an inclusive canteen-local period. <c>Ordered</c> counts portions in orders that are not
/// cancelled (D6); <c>TurnedAway</c> counts portions sold-out dishes turned away (R19). Each dish's <c>Ratings</c> and
/// <c>ThumbsUp</c> count the students' ratings (R31) on orders of the period; <c>LikedShare</c> is <c>null</c> with none,
/// never 0 (D65). Each day's <c>Takings</c> is its money (D66), a day with none all zeros; the totals' are their sum.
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
            .Select(day => new GetPeriodReportDayResponse(
                day.Date,
                day.Cooked,
                day.Ordered,
                day.PickedUp,
                day.NoShow,
                day.TurnedAway,
                TakingsResponse.From(money.GetValueOrDefault(day.Date) ?? DayTakings.None(day.Date))))
            .ToArray();
        var dishes = report.Dishes
            .Select(dish => new GetPeriodReportDishResponse(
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
                dish.Ratings == 0 ? null : Math.Round((double)dish.ThumbsUp / dish.Ratings, 4)))
            .ToArray();

        var pickedUp = days.Sum(day => day.PickedUp);
        var noShow = days.Sum(day => day.NoShow);
        var completed = pickedUp + noShow;
        var noShowRate = completed == 0 ? 0d : Math.Round((double)noShow / completed, 4);

        var totals = new GetPeriodReportTotalsResponse(
            days.Length,
            days.Sum(day => day.Cooked),
            days.Sum(day => day.Ordered),
            pickedUp,
            noShow,
            days.Sum(day => day.TurnedAway),
            noShowRate,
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
    TakingsResponse Takings);

public sealed record GetPeriodReportDayResponse(
    DateOnly Date,
    int Cooked,
    int Ordered,
    int PickedUp,
    int NoShow,
    int TurnedAway,
    TakingsResponse Takings);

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
    double? LikedShare);
