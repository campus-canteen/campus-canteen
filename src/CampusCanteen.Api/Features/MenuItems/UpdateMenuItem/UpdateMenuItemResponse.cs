using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public static class UpdateMenuItemResponse
{
    public static MenuItemResponse From(MenuItem item) => MenuItemResponse.From(item);
}
