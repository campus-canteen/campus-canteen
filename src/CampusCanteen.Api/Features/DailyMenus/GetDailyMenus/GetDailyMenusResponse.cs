using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public sealed record GetDailyMenusResponse(IReadOnlyList<GetDailyMenusResponseItem> Items)
{
    public static GetDailyMenusResponse From(IEnumerable<DailyMenu> menus)
    {
        ArgumentNullException.ThrowIfNull(menus);
        return new(menus.Select(GetDailyMenusResponseItem.From).ToArray());
    }
}
