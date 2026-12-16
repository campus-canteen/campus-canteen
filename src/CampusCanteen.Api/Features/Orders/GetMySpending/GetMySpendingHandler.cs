using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.GetMySpending;

/// <summary>
/// UC-40: what the student has paid for their orders (R38) over an inclusive canteen-local period of menu dates, per month
/// and by method, with the dishes they paid for most, read without loading any aggregate. Both dates are required and at
/// most <see cref="SpendingErrors.MaxPeriodDays"/> days, both included; a period that ends in the future is accepted (a
/// <c>Wallet</c> order is charged when it is placed). A student who paid nothing gets every month as zeros, never a 404.
/// </summary>
public sealed class GetMySpendingHandler(IStudentSpendingReader spending)
    : IQueryHandler<GetMySpendingQuery, GetMySpendingResponse>
{
    /// <summary>How many dishes the answer's <c>topDishes</c> holds at most.</summary>
    public const int TopDishes = 5;

    public async Task<Result<GetMySpendingResponse>> HandleAsync(GetMySpendingQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query is not { From: { } from, To: { } to })
        {
            return SpendingErrors.PeriodRequired;
        }

        if (from > to)
        {
            return SpendingErrors.InvalidPeriod;
        }

        if (to.DayNumber - from.DayNumber >= SpendingErrors.MaxPeriodDays)
        {
            return SpendingErrors.PeriodTooLong;
        }

        var paid = await spending.GetAsync(query.StudentId, from, to, TopDishes, cancellationToken);
        return GetMySpendingResponse.FromSpending(from, to, paid);
    }
}
