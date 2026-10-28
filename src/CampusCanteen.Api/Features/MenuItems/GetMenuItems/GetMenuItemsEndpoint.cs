using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

/// <summary><c>GET /api/v1/menu-items?category=&amp;isActive=</c>: issue #9 (README §7).</summary>
public static class GetMenuItemsEndpoint
{
    public const string Name = "GetMenuItems";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync).WithName(Name);

    private static async Task<Results<Ok<GetMenuItemsResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetMenuItemsRequest request,
        IQueryHandler<GetMenuItemsQuery, GetMenuItemsResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
