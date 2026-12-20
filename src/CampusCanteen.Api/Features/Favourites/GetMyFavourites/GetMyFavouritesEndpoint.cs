using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Favourites.GetMyFavourites;

/// <summary><c>GET /api/v1/me/favourites</c>: the signed-in student's starred dishes (R43, README §7).</summary>
public static class GetMyFavouritesEndpoint
{
    public const string Name = "GetMyFavourites";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapGet("/favourites", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<Ok<GetMyFavouritesResponse>, ProblemHttpResult>> HandleAsync(
        ClaimsPrincipal user,
        IQueryHandler<GetMyFavouritesQuery, GetMyFavouritesResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMyFavouritesQuery(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
