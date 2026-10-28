using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

public sealed class GetDailyMenuByIdHandler(IDailyMenuRepository dailyMenus)
    : IQueryHandler<GetDailyMenuByIdQuery, GetDailyMenuByIdResponse>
{
    public async Task<Result<GetDailyMenuByIdResponse>> HandleAsync(GetDailyMenuByIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var menu = await dailyMenus.GetByIdAsync(query.Id, cancellationToken);
        return menu.IsSuccess ? GetDailyMenuByIdResponse.From(menu.Value) : menu.Error;
    }
}
