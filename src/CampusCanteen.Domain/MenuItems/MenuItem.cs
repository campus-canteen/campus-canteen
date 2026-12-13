namespace CampusCanteen.Domain.MenuItems;

/// <summary>A dish the canteen can put on a daily menu (aggregate root).</summary>
public sealed class MenuItem
{
    /// <summary>The longest description a dish may have, in characters, after trimming (R21).</summary>
    public const int DescriptionMaxLength = 300;

    // EF Core binds this constructor too; it sets the other columns through their private setters (step F5: at most five
    // parameters, and the model unchanged, which ModelMatchesMigrationsTests checks).
    private MenuItem(Guid id, string name, string category, Price price)
    {
        Id = id;
        Name = name;
        Category = category;
        Price = price;
        Description = string.Empty;
    }

    public Guid Id { get; }

    public string Name { get; private set; }

    public string Category { get; private set; }

    public Price Price { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>What the dish is, in words (R21); empty when the manager wrote none.</summary>
    public string Description { get; private set; }

    /// <summary>The allergens the manager entered, only from the EU's 14 (R22); <see cref="Allergens.None"/> means none were entered.</summary>
    public Allergens Allergens { get; private set; }

    /// <summary>
    /// Creates an active dish with a new, time-ordered id (D21). Name uniqueness (R12) needs all dishes: the handler checks
    /// it. <see cref="SetActive"/> deactivates it.
    /// </summary>
    /// <param name="category">Optional; <c>null</c> or blank is stored as an empty category.</param>
    /// <param name="description">Optional; <c>null</c> or blank is stored as an empty description (R21).</param>
    public static Result<MenuItem> Create(
        string name,
        string? category,
        Price price,
        string? description = null,
        Allergens allergens = Allergens.None)
    {
        ArgumentNullException.ThrowIfNull(price);

        var valid = Validate(name, description, allergens);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        return new MenuItem(Guid.CreateVersion7(), name.Trim(), Clean(category), price)
        {
            IsActive = true,
            Description = Clean(description),
            Allergens = allergens,
        };
    }

    /// <summary>Replaces every detail but the active state; all or nothing.</summary>
    /// <param name="category">Optional; <c>null</c> or blank is stored as an empty category.</param>
    /// <param name="description">Optional; <c>null</c> or blank clears it (R21).</param>
    public Result Update(string name, string? category, Price price, string? description, Allergens allergens)
    {
        ArgumentNullException.ThrowIfNull(price);

        var valid = Validate(name, description, allergens);
        if (valid.IsFailure)
        {
            return valid;
        }

        Name = name.Trim();
        Category = Clean(category);
        Price = price;
        Description = Clean(description);
        Allergens = allergens;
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

    /// <summary>R12 (a name), R21 (the description's length, trimmed), R22 (allergens only from the list).</summary>
    private static Result Validate(string name, string? description, Allergens allergens)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return MenuItemErrors.NameRequired;
        }

        if (Clean(description).Length > DescriptionMaxLength)
        {
            return MenuItemErrors.DescriptionTooLong;
        }

        return AllergenList.IsFromList(allergens) ? Result.Success() : MenuItemErrors.UnknownAllergen(((int)allergens).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static string Clean(string? text) => text?.Trim() ?? string.Empty;
}
