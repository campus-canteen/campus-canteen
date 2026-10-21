namespace CampusCanteen.Domain.MenuItems;

public sealed class MenuItem
{
    private MenuItem(Guid id, string name, string category, Price price, bool isActive)
    {
        Id = id;
        Name = name;
        Category = category;
        Price = price;
        IsActive = isActive;
    }

    public Guid Id { get; }
    public string Name { get; private set; }
    public string Category { get; private set; }
    public Price Price { get; private set; }
    public bool IsActive { get; private set; }

    public static Result<MenuItem> Create(
        Guid id,
        string name,
        string category,
        Price price,
        bool isActive = true)
    {
        if (id == Guid.Empty)
        {
            return Error.Validation("MenuItem.InvalidId", "Menu item Id is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return MenuItemErrors.NameRequired;
        }

        ArgumentNullException.ThrowIfNull(price);
        return new MenuItem(id, name.Trim(), category?.Trim() ?? string.Empty, price, isActive);
    }

    public Result Update(string name, string category, Price price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return MenuItemErrors.NameRequired;
        }

        ArgumentNullException.ThrowIfNull(price);
        Name = name.Trim();
        Category = category?.Trim() ?? string.Empty;
        Price = price;
        return Result.Success();
    }

    public Result Deactivate()
    {
        IsActive = false;
        return Result.Success();
    }

    public Result Activate()
    {
        IsActive = true;
        return Result.Success();
    }
}
