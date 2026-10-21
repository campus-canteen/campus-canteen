using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

namespace CampusCanteen.Api.Features.DailyMenus;

public static class DailyMenusEndpoints
{
    /// <summary>Route group for the DailyMenus resource (under the API version group). Each slice maps its own route inside its folder.</summary>
    public static IEndpointRouteBuilder MapDailyMenusEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/daily-menus").WithTags("DailyMenus");

        PublishDailyMenuEndpoint.Map(group);
        GetDailyMenuByIdEndpoint.Map(group);
        GetDailyMenusEndpoint.Map(group);
        GetDailyMenuEndpoint.Map(group);
        UpdateDailyMenuEndpoint.Map(group);
        DeleteDailyMenuEndpoint.Map(group);

        return app;
    }
}
