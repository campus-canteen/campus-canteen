using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

/// <summary><c>DELETE /api/v1/menu-items/{id}</c>: issue #11 (README §7). "Item in use" (R13) arrives with Sprint 2 handlers.</summary>
public static class DeleteMenuItemEndpoint
{
    public const string Name = "DeleteMenuItem";

    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/{id:guid}", HandleAsync).WithName(Name);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] DeleteMenuItemRequest request,
        IMenuItemRepository repository,
        CancellationToken cancellationToken)
    {
        var deleted = await repository.DeleteAsync(request.Id, cancellationToken);

        return deleted.IsSuccess
            ? TypedResults.NoContent()
            : deleted.Error.ToProblem();
    }
}
