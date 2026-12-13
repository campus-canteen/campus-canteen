namespace CampusCanteen.Domain.Orders;

public static class OrderErrors
{
    public static Error NotFound(Guid id) => Error.NotFound("Order.NotFound", $"Order '{id}' was not found.");

    public static Error DuplicateId(Guid id) => Error.Conflict("Order.DuplicateId", $"Order '{id}' already exists.");

    public static Error OrdersClosed => Error.BusinessRule("Order.OrdersClosed", "Orders for this menu date are closed.");

    public static Error AlreadyExists => Error.Conflict("Order.AlreadyExists", "The student already has an active order for this menu date.");

    public static Error StudentRequired => Error.Validation("Order.StudentRequired", "A student id is required.");

    public static Error MenuDateRequired => Error.Validation("Order.MenuDateRequired", "A menu date is required.");

    public static Error PlacedAtRequired => Error.Validation("Order.PlacedAtRequired", "The time the order was placed is required.");

    public static Error EmptyLines => Error.Validation("Order.EmptyLines", "An order needs at least one line.");

    public static Error MenuItemRequired => Error.Validation("Order.MenuItemRequired", "Every order line needs a menu item id.");

    public static Error InvalidQuantity => Error.Validation("Order.InvalidQuantity", "Quantity must be at least 1.");

    public static Error DuplicateLine => Error.Validation("Order.DuplicateLine", "A dish can appear only once in an order.");

    public static Error InvalidTransition(OrderStatus from, OrderStatus to) =>
        Error.Conflict("Order.InvalidTransition", $"An order cannot go from {from} to {to}.");

    public static Error NotOnMenuDate => Error.BusinessRule("Order.NotOnMenuDate", "An order can only be picked up on its menu date.");

    public static Error CancelWindowClosed => Error.BusinessRule("Order.CancelWindowClosed", "The cancellation window has closed.");

    public static Error InvalidDateRange => Error.Validation("Order.InvalidDateRange", "'from' must not be after 'to'.");

    public static Error InvalidPage => Error.Validation("Order.InvalidPage", "'page' must be 1 or more.");

    public static Error TooManyPortions(Guid menuItemId, int maxPerOrder) =>
        Error.BusinessRule("Order.TooManyPortions", $"An order can hold at most {maxPerOrder} of dish '{menuItemId}'.");

    public static Error PaymentInvalid => Error.Validation("Order.PaymentInvalid", "'payment' must be 'Wallet' or 'AtCounter'.");

    public static Error TooEarlyForNoShow => Error.BusinessRule("Order.TooEarlyForNoShow", "The pickup window has not ended yet.");
}
