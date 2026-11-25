using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.GetDayOrders;

/// <summary>
/// UC-19: one day's orders for the counter, every status but cancelled, by pickup start, then the student's name. Any
/// date may be read (yesterday's no-shows included); a day without orders is an empty list.
/// </summary>
public sealed class GetDayOrdersHandler(IDayOrdersReader orders) : IQueryHandler<GetDayOrdersQuery, GetDayOrdersResponse>
{
    public async Task<Result<GetDayOrdersResponse>> HandleAsync(GetDayOrdersQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.MenuDate == default)
        {
            return OrderErrors.MenuDateRequired;
        }

        var rows = await orders.GetAsync(query.MenuDate, cancellationToken);
        return GetDayOrdersResponse.From(query.MenuDate, rows);
    }
}
