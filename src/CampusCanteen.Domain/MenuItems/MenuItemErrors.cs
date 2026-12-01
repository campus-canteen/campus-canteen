namespace CampusCanteen.Domain.MenuItems;

public static class MenuItemErrors
{
    public static Error NameRequired => Error.Validation("MenuItem.NameRequired", "Menu item name is required.");

    public static Error DescriptionTooLong => Error.Validation("MenuItem.DescriptionTooLong", $"A dish description has at most {MenuItem.DescriptionMaxLength} characters.");

    public static Error UnknownAllergen(string? name) => Error.Validation("MenuItem.UnknownAllergen", $"'{name}' is not one of the 14 allergens of the list.");

    public static Error InvalidPrice => Error.Validation("MenuItem.InvalidPrice", "Price must be greater than zero.");

    public static Error NotFound(Guid id) => Error.NotFound("MenuItem.NotFound", $"Menu item '{id}' was not found.");

    public static Error DuplicateId(Guid id) => Error.Conflict("MenuItem.DuplicateId", $"Menu item '{id}' already exists.");

    public static Error DuplicateName => Error.Conflict("MenuItem.DuplicateName", "A menu item with this name already exists.");

    public static Error InUse => Error.Conflict("MenuItem.InUse", "The menu item is on a daily menu; deactivate it instead.");

    public static Error Inactive(Guid id) => Error.BusinessRule("MenuItem.Inactive", $"Menu item '{id}' is inactive and cannot be put on a menu.");
}
