using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

public static class GetDailyMenuByIdResponse
{
    public static DailyMenuResponse From(DailyMenu menu) => DailyMenuResponse.From(menu);
}
