using System.Globalization;

using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.GetMySpending;

/// <summary>
/// What the student paid (R38) for orders whose menu date is from <paramref name="From"/> to <paramref name="To"/>, both
/// included, in RON. <paramref name="Months"/> holds every calendar month of the period in order, a month with nothing
/// paid as zeros; <paramref name="Total"/>, <paramref name="Wallet"/>, <paramref name="AtCounter"/> and
/// <paramref name="Orders"/> (how many orders counted) are the sums of the months. <paramref name="TopDishes"/>: the
/// dishes with the most money paid, highest first, <see cref="GetMySpendingHandler.TopDishes"/> at most.
/// </summary>
public sealed record GetMySpendingResponse(
    DateOnly From,
    DateOnly To,
    decimal Total,
    decimal Wallet,
    decimal AtCounter,
    int Orders,
    IReadOnlyList<GetMySpendingMonthResponse> Months,
    IReadOnlyList<GetMySpendingDishResponse> TopDishes)
{
    public static GetMySpendingResponse FromSpending(DateOnly from, DateOnly to, StudentSpending spending)
    {
        ArgumentNullException.ThrowIfNull(spending);

        var paid = spending.Months.ToDictionary(month => (month.Year, month.Month));
        var months = MonthsOf(from, to)
            .Select(month => GetMySpendingMonthResponse.From(month, paid.GetValueOrDefault((month.Year, month.Month))))
            .ToArray();

        return new(
            from,
            to,
            months.Sum(month => month.Total),
            months.Sum(month => month.Wallet),
            months.Sum(month => month.AtCounter),
            months.Sum(month => month.Orders),
            months,
            spending.TopDishes.Select(GetMySpendingDishResponse.From).ToArray());
    }

    /// <summary>
    /// The first day of every calendar month the period touches, oldest first. Counted from the first month, so the last
    /// month of the calendar is never stepped past.
    /// </summary>
    private static IEnumerable<DateOnly> MonthsOf(DateOnly from, DateOnly to)
    {
        var first = new DateOnly(from.Year, from.Month, 1);
        var monthsAfterFirst = ((to.Year - from.Year) * 12) + to.Month - from.Month;
        return Enumerable.Range(0, monthsAfterFirst + 1).Select(first.AddMonths);
    }
}

/// <summary>
/// One calendar month of menu dates, <paramref name="Month"/> as <c>yyyy-MM</c>: the money paid by wallet and at the
/// counter, their sum, and how many orders counted. All zeros when nothing was paid.
/// </summary>
public sealed record GetMySpendingMonthResponse(string Month, decimal Total, decimal Wallet, decimal AtCounter, int Orders)
{
    /// <param name="month">Any day of the month.</param>
    /// <param name="paid">The month's row, <c>null</c> when it has no counted order.</param>
    public static GetMySpendingMonthResponse From(DateOnly month, SpendingMonthRow? paid)
    {
        var row = paid ?? new SpendingMonthRow(month.Year, month.Month, 0m, 0m, 0);
        return new(
            month.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            row.Wallet + row.AtCounter,
            row.Wallet,
            row.AtCounter,
            row.Orders);
    }
}

/// <summary>
/// One dish the student paid for: the portions and their money in RON; <paramref name="Name"/> is <c>null</c> when the
/// dish no longer exists.
/// </summary>
public sealed record GetMySpendingDishResponse(Guid MenuItemId, string? Name, int Portions, decimal Amount)
{
    public static GetMySpendingDishResponse From(SpendingDishRow dish)
    {
        ArgumentNullException.ThrowIfNull(dish);
        return new(dish.MenuItemId, dish.Name, dish.Portions, dish.Amount);
    }
}
