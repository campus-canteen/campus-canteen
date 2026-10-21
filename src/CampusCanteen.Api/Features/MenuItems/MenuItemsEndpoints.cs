using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

namespace CampusCanteen.Api.Features.MenuItems;

public static class MenuItemsEndpoints
{
    /// <summary>Route group for the MenuItems resource (under the API version group). Each slice maps its own route inside its folder.</summary>
    public static IEndpointRouteBuilder MapMenuItemsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/menu-items").WithTags("MenuItems");

        CreateMenuItemEndpoint.Map(group);
        GetMenuItemByIdEndpoint.Map(group);
        GetMenuItemsEndpoint.Map(group);
        UpdateMenuItemEndpoint.Map(group);
        DeleteMenuItemEndpoint.Map(group);

        return app;
    }
}
