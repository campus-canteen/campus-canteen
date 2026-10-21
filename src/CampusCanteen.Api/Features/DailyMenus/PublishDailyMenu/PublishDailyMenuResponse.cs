using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public static class PublishDailyMenuResponse
{
    public static DailyMenuResponse From(DailyMenu menu) => DailyMenuResponse.From(menu);
}
