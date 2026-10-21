using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public static class CreateMenuItemResponse
{
    public static MenuItemResponse From(MenuItem item) => MenuItemResponse.From(item);
}
