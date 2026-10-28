using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;

public sealed class GetDailyMenuHandler(IDailyMenuRepository dailyMenus)
    : IQueryHandler<GetDailyMenuQuery, GetDailyMenuResponse>
{
    public async Task<Result<GetDailyMenuResponse>> HandleAsync(GetDailyMenuQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var menu = await dailyMenus.GetByDateAsync(query.Date, cancellationToken);
        return menu.IsSuccess ? GetDailyMenuResponse.From(menu.Value) : menu.Error;
    }
}
