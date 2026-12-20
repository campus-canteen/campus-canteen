namespace CampusCanteen.Domain.Favourites;

public static class FavouriteErrors
{
    public static Error StudentRequired => Error.Validation("Favourite.StudentRequired", "A student id is required.");

    public static Error MenuItemRequired => Error.Validation("Favourite.MenuItemRequired", "A menu item id is required.");
}
