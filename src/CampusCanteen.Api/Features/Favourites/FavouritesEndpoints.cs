using CampusCanteen.Api.Features.Favourites.GetMyFavourites;
using CampusCanteen.Api.Features.Favourites.StarDish;
using CampusCanteen.Api.Features.Favourites.UnstarDish;

namespace CampusCanteen.Api.Features.Favourites;

public static class FavouritesEndpoints
{
    /// <summary>The signed-in student's starred dishes (R43): <c>/me/favourites</c>, the student taken from the cookie.</summary>
    public static IEndpointRouteBuilder MapFavouritesEndpoints(this IEndpointRouteBuilder app)
    {
        var meGroup = app.MapGroup("/me").WithTags("Favourites");
        GetMyFavouritesEndpoint.Map(meGroup);
        StarDishEndpoint.Map(meGroup);
        UnstarDishEndpoint.Map(meGroup);
        return app;
    }
}
