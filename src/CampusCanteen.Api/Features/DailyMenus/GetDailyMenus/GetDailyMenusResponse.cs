using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public static class GetDailyMenusResponse
{
    public static IReadOnlyList<DailyMenuResponse> From(IEnumerable<DailyMenu> menus) =>
        menus.Select(DailyMenuResponse.From).ToArray();
}
