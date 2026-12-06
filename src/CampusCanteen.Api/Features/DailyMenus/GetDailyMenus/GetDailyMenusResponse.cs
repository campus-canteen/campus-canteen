using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public sealed record GetDailyMenusResponse(IReadOnlyList<GetDailyMenusResponseItem> Items)
{
    public static GetDailyMenusResponse From(IEnumerable<DailyMenu> menus, int sharePercent)
    {
        ArgumentNullException.ThrowIfNull(menus);
        return new(menus.Select(menu => GetDailyMenusResponseItem.From(menu, sharePercent)).ToArray());
    }
}
