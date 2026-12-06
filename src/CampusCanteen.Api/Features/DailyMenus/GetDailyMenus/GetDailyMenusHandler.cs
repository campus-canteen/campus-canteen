using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public sealed class GetDailyMenusHandler(IDailyMenuRepository dailyMenus, IOptions<CanteenOptions> options)
    : IQueryHandler<GetDailyMenusQuery, GetDailyMenusResponse>
{
    public async Task<Result<GetDailyMenusResponse>> HandleAsync(GetDailyMenusQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.From > query.To)
        {
            return DailyMenuErrors.InvalidDateRange;
        }

        var menus = await dailyMenus.GetAllAsync(query.From, query.To, cancellationToken);
        return GetDailyMenusResponse.From(menus, options.Value.MaxShareOfDishPercent);
    }
}
