using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.Favourites.GetMyFavourites;

/// <summary>
/// The student's starred dishes, newest first (R43); none is an empty list. Each says whether the dish is offered now
/// (<c>isActive</c>): a deactivated dish stays starred.
/// </summary>
public sealed record GetMyFavouritesResponse(IReadOnlyList<FavouriteDishResponse> Items)
{
    public static GetMyFavouritesResponse From(IReadOnlyList<FavouriteDish> favourites, IReadOnlyList<MenuItem> dishes)
    {
        ArgumentNullException.ThrowIfNull(favourites);
        ArgumentNullException.ThrowIfNull(dishes);

        var byId = dishes.ToDictionary(dish => dish.Id);

        // The cascade deletes a star with its dish; one deleted between the two reads is left out.
        return new(favourites
            .Where(favourite => byId.ContainsKey(favourite.MenuItemId))
            .Select(favourite => FavouriteDishResponse.From(favourite, byId[favourite.MenuItemId]))
            .ToArray());
    }
}

public sealed record FavouriteDishResponse(Guid MenuItemId, string Name, string Category, decimal Price, bool IsActive, DateTime StarredAtUtc)
{
    public static FavouriteDishResponse From(FavouriteDish favourite, MenuItem dish)
    {
        ArgumentNullException.ThrowIfNull(favourite);
        ArgumentNullException.ThrowIfNull(dish);
        return new(dish.Id, dish.Name, dish.Category, dish.Price.Amount, dish.IsActive, favourite.CreatedAtUtc);
    }
}
