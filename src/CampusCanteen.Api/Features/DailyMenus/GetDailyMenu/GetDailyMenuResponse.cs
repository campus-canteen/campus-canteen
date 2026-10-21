using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;

public static class GetDailyMenuResponse
{
    public static DailyMenuResponse From(DailyMenu menu) => DailyMenuResponse.From(menu);
}
