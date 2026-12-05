namespace CampusCanteen.Domain.Carts;

public static class CartErrors
{
    public static Error NotFound => Error.NotFound("Cart.NotFound", "There is no cart for this student and menu date.");

    public static Error StudentRequired => Error.Validation("Cart.StudentRequired", "A student id is required.");

    public static Error MenuDateRequired => Error.Validation("Cart.MenuDateRequired", "A menu date is required.");

    public static Error UpdatedAtRequired => Error.Validation("Cart.UpdatedAtRequired", "The time the cart was saved is required.");

    public static Error MenuItemRequired => Error.Validation("Cart.MenuItemRequired", "Every cart line needs a menu item id.");

    public static Error InvalidQuantity => Error.Validation("Cart.InvalidQuantity", "Quantity must be at least 1.");

    public static Error DuplicateLine => Error.Validation("Cart.DuplicateLine", "A dish can appear only once in a cart.");
}
