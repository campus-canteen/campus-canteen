using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Valid dishes for arranging handler tests, built through the real domain factory.</summary>
public static class MenuItemBuilder
{
    public static MenuItem Active(string name) => MenuItem.Create(name, "Soup", Price.Create(10m).Value).Value;

    public static MenuItem Inactive(string name)
    {
        var item = Active(name);
        item.SetActive(false);
        return item;
    }
}
