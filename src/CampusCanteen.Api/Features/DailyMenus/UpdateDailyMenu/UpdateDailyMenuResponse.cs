using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public static class UpdateDailyMenuResponse
{
    public static DailyMenuResponse From(DailyMenu menu) => DailyMenuResponse.From(menu);
}
