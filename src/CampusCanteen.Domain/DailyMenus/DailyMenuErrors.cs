namespace CampusCanteen.Domain.DailyMenus;

public static class DailyMenuErrors
{
    public static Error NotFound(Guid id) => Error.NotFound("DailyMenu.NotFound", $"Daily menu '{id}' was not found.");
    public static Error DuplicateId(Guid id) => Error.Conflict("DailyMenu.DuplicateId", $"Daily menu '{id}' already exists.");
    public static Error InvalidDate => Error.Validation("DailyMenu.InvalidDate", "A daily menu date is required.");
    public static Error DateInPast => Error.Validation("DailyMenu.DateInPast", "A daily menu can only be published for today or a future date.");
    public static Error EmptyEntries => Error.Validation("DailyMenu.EmptyEntries", "A daily menu needs at least one dish.");
    public static Error EmptySlots => Error.Validation("DailyMenu.EmptySlots", "A daily menu needs at least one pickup slot.");
    public static Error DuplicateItem => Error.Validation("DailyMenu.DuplicateItem", "A dish can appear only once on a daily menu.");
    public static Error SoldOut(Guid menuItemId) => Error.Conflict("DailyMenu.SoldOut", $"Dish '{menuItemId}' does not have enough portions.");
    public static Error ItemNotOnMenu(Guid menuItemId) => Error.BusinessRule("DailyMenu.ItemNotOnMenu", $"Dish '{menuItemId}' is not on the menu.");
    public static Error SlotFull => Error.Conflict("PickupSlot.Full", "The pickup slot is full.");
    public static Error SlotNotFound => Error.BusinessRule("PickupSlot.NotFound", "The pickup slot is not on the menu.");
}
