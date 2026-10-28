using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

/// <summary><c>GET /api/v1/menu-items/{id}</c>: issue #8 (README §7).</summary>
public static class GetMenuItemByIdEndpoint
{
    public const string Name = "GetMenuItemById";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:guid}", HandleAsync).WithName(Name);

    private static async Task<Results<Ok<GetMenuItemByIdResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetMenuItemByIdRequest request,
        IQueryHandler<GetMenuItemByIdQuery, GetMenuItemByIdResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
