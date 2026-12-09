namespace CampusCanteen.Domain.Ratings;

public static class DishRatingErrors
{
    public static Error EmptyRatings => Error.Validation("DishRating.EmptyRatings", "At least one dish must be rated.");

    public static Error MenuItemRequired => Error.Validation("DishRating.MenuItemRequired", "Every rating needs a menu item id.");

    public static Error LikedRequired => Error.Validation("DishRating.LikedRequired", "Every rating needs 'liked': true or false.");

    public static Error DuplicateDish => Error.Validation("DishRating.DuplicateDish", "A dish can be rated only once in a request.");

    public static Error DishNotOnOrder(Guid menuItemId) =>
        Error.Validation("DishRating.DishNotOnOrder", $"Dish '{menuItemId}' is not on this order.");

    public static Error OrderNotPickedUp => Error.Conflict("DishRating.OrderNotPickedUp", "Only a picked-up order can be rated.");

    public static Error RatingClosed => Error.BusinessRule(
        "DishRating.RatingClosed",
        $"An order can be rated only until {DishRating.RatingDays} days after its menu date.");
}
