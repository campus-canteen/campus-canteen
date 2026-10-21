using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public static class GetMenuItemByIdResponse
{
    public static MenuItemResponse From(MenuItem item) => MenuItemResponse.From(item);
}
