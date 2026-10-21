using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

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
        IMenuItemRepository repository,
        CancellationToken cancellationToken)
    {
        var item = await repository.GetByIdAsync(request.Id, cancellationToken);

        return item.IsSuccess
            ? TypedResults.Ok(GetMenuItemByIdResponse.From(item.Value))
            : item.Error.ToProblem();
    }
}
