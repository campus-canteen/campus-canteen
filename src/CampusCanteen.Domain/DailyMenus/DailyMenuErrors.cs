namespace CampusCanteen.Domain.DailyMenus;

public static class DailyMenuErrors
{
    public static Error DateRequired => Error.Validation("DailyMenu.DateRequired", "A daily menu date is required.");

    public static Error DateInPast => Error.Validation("DailyMenu.DateInPast", "A daily menu can only be published for today or a future date.");

    public static Error InvalidDateRange => Error.Validation("DailyMenu.InvalidDateRange", "'from' must not be after 'to'.");

    public static Error EmptyEntries => Error.Validation("DailyMenu.EmptyEntries", "A daily menu needs at least one dish.");

    public static Error EmptySlots => Error.Validation("DailyMenu.EmptySlots", "A daily menu needs at least one pickup slot.");

    public static Error MenuItemRequired => Error.Validation("DailyMenu.MenuItemRequired", "Every entry needs a menu item id.");

    public static Error DuplicateItem => Error.Validation("DailyMenu.DuplicateItem", "A dish can appear only once on a daily menu.");

    public static Error DuplicateSlot => Error.Validation("DailyMenu.DuplicateSlot", "Two pickup slots cannot start at the same time.");

    public static Error InvalidQuantity => Error.Validation("DailyMenu.InvalidQuantity", "Quantity must be at least 1.");

    public static Error InvalidPortions(Guid menuItemId) =>
        Error.Validation("DailyMenu.InvalidPortions", $"Dish '{menuItemId}' needs more than 0 portions.");

    public static Error NotFound(Guid id) => Error.NotFound("DailyMenu.NotFound", $"Daily menu '{id}' was not found.");

    public static Error NotFoundForDate(DateOnly date) => Error.NotFound("DailyMenu.NotFound", $"No daily menu is published for {date:yyyy-MM-dd}.");

    public static Error DuplicateId(Guid id) => Error.Conflict("DailyMenu.DuplicateId", $"Daily menu '{id}' already exists.");

    public static Error AlreadyPublished(DateOnly date) =>
        Error.Conflict("DailyMenu.AlreadyPublished", $"A daily menu is already published for {date:yyyy-MM-dd}.");

    /// <summary>The code of <see cref="SoldOut"/>, for a handler that records the refusal (R19).</summary>
    public const string SoldOutCode = "DailyMenu.SoldOut";

    public static Error SoldOut(Guid menuItemId) => Error.Conflict(SoldOutCode, $"Dish '{menuItemId}' does not have enough portions.");

    public static Error InUse(Guid id) => Error.Conflict("DailyMenu.InUse", $"Daily menu '{id}' already has orders for what is being removed.");

    public static Error ItemNotOnMenu(Guid menuItemId) => Error.BusinessRule("DailyMenu.ItemNotOnMenu", $"Dish '{menuItemId}' is not on the menu.");

    public static Error UnknownMenuItem(Guid menuItemId) => Error.BusinessRule("DailyMenu.UnknownMenuItem", $"Dish '{menuItemId}' does not exist.");

    public static Error Locked(DateOnly date) =>
        Error.BusinessRule("DailyMenu.Locked", $"The menu of {date:yyyy-MM-dd} is locked: its order cutoff has passed.");

    public static Error BelowReserved => Error.BusinessRule("DailyMenu.BelowReserved", "Portions or capacity cannot drop below what is already ordered.");

    public static Error ReleaseExceedsReserved => Error.Validation("DailyMenu.ReleaseExceedsReserved", "Cannot release more than was reserved.");

    public static Error InvalidCapacity => Error.Validation("PickupSlot.InvalidCapacity", "A pickup slot needs a capacity of at least 1.");

    public static Error InvalidWindow => Error.Validation("PickupWindow.Invalid", "Pickup window start must be before its end.");

    public static Error SlotNotFound => Error.BusinessRule("PickupSlot.NotFound", "The pickup slot is not on the menu.");

    public static Error SlotFull => Error.Conflict("PickupSlot.Full", "The pickup slot is full.");

    public static Error SlotNotBooked => Error.Validation("PickupSlot.NotBooked", "The pickup slot has no bookings to release.");
}
