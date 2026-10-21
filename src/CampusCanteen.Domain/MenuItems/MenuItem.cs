namespace CampusCanteen.Domain.MenuItems;

/// <summary>A dish the canteen can put on a daily menu (aggregate root).</summary>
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

    /// <param name="category">Optional; <c>null</c> or blank is stored as an empty category.</param>
    public static Result<MenuItem> Create(Guid id, string name, string? category, Price price, bool isActive = true)
    {
        ArgumentNullException.ThrowIfNull(price);

        if (id == Guid.Empty)
        {
            return MenuItemErrors.IdRequired;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return MenuItemErrors.NameRequired;
        }

        return new MenuItem(id, name.Trim(), category?.Trim() ?? string.Empty, price, isActive);
    }

    /// <param name="category">Optional; <c>null</c> or blank is stored as an empty category.</param>
    public Result Update(string name, string? category, Price price)
    {
        ArgumentNullException.ThrowIfNull(price);

        if (string.IsNullOrWhiteSpace(name))
        {
            return MenuItemErrors.NameRequired;
        }

        Name = name.Trim();
        Category = category?.Trim() ?? string.Empty;
        Price = price;
        return Result.Success();
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
