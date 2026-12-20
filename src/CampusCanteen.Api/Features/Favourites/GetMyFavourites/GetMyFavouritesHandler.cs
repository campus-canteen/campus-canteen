using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.Favourites.GetMyFavourites;

/// <summary>R43: the signed-in student's starred dishes, newest first, with what the menu and Me show of each. Never 404.</summary>
public sealed class GetMyFavouritesHandler(IFavouriteDishRepository favourites, IMenuItemRepository menuItems)
    : IQueryHandler<GetMyFavouritesQuery, GetMyFavouritesResponse>
{
    public async Task<Result<GetMyFavouritesResponse>> HandleAsync(GetMyFavouritesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var starred = await favourites.GetForStudentAsync(query.StudentId, cancellationToken);
        if (starred.Count == 0)
        {
            return new GetMyFavouritesResponse([]);
        }

        var dishes = await menuItems.GetByIdsAsync(starred.Select(favourite => favourite.MenuItemId).ToArray(), cancellationToken);
        return GetMyFavouritesResponse.From(starred, dishes);
    }
}
