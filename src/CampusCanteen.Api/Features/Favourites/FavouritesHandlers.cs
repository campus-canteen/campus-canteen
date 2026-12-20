using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Favourites.GetMyFavourites;
using CampusCanteen.Api.Features.Favourites.StarDish;
using CampusCanteen.Api.Features.Favourites.UnstarDish;

namespace CampusCanteen.Api.Features.Favourites;

public static class FavouritesHandlers
{
    public static IServiceCollection AddFavouritesHandlers(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetMyFavouritesQuery, GetMyFavouritesResponse>, GetMyFavouritesHandler>();
        services.AddScoped<ICommandHandler<StarDishCommand>, StarDishHandler>();
        services.AddScoped<ICommandHandler<UnstarDishCommand>, UnstarDishHandler>();
        return services;
    }
}
