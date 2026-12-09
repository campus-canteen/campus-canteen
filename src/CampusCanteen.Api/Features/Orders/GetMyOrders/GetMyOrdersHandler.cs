using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Orders.GetMyOrders;

/// <summary>
/// UC-08: one page of a student's orders, newest menu date first. A student with no orders gets an empty page. Each order
/// says whether it can be rated today (R31), so the UI holds no rule of its own.
/// </summary>
public sealed class GetMyOrdersHandler(IStudentOrdersReader orders, IOptions<CanteenOptions> options, CanteenClock clock)
    : IQueryHandler<GetMyOrdersQuery, GetMyOrdersResponse>
{
    private readonly int _pageSize = options.Value.OrdersPageSize;

    public async Task<Result<GetMyOrdersResponse>> HandleAsync(GetMyOrdersQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.StudentId == Guid.Empty)
        {
            return OrderErrors.StudentRequired;
        }

        if (query.From > query.To)
        {
            return OrderErrors.InvalidDateRange;
        }

        if (query.Page < 1)
        {
            return OrderErrors.InvalidPage;
        }

        var page = await orders.GetAsync(
            query.StudentId,
            query.From,
            query.To,
            (query.Page - 1) * _pageSize,
            _pageSize,
            cancellationToken);
        return GetMyOrdersResponse.From(page, query.Page, _pageSize, clock.Today);
    }
}
