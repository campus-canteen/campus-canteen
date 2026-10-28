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

    /// <summary>Creates a dish with a new, time-ordered id (D21). Name uniqueness (R12) needs all dishes: the handler checks it.</summary>
    /// <param name="category">Optional; <c>null</c> or blank is stored as an empty category.</param>
    public static Result<MenuItem> Create(string name, string? category, Price price, bool isActive = true)
    {
        ArgumentNullException.ThrowIfNull(price);

        if (string.IsNullOrWhiteSpace(name))
        {
            return MenuItemErrors.NameRequired;
        }

        return new MenuItem(Guid.CreateVersion7(), name.Trim(), category?.Trim() ?? string.Empty, price, isActive);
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

    /// <summary><c>true</c> activates, <c>false</c> deactivates, <c>null</c> keeps the current state.</summary>
    public void SetActive(bool? isActive)
    {
        if (isActive is { } value)
        {
            IsActive = value;
        }
    }
}
