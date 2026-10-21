using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public static class GetMenuItemByIdEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", HandleAsync).WithName("GetMenuItemById");
    }

    private static async Task<IResult> HandleAsync(Guid id, IMenuItemRepository repository, CancellationToken cancellationToken)
    {
        var result = await repository.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(GetMenuItemByIdResponse.From(result.Value)) : result.Error.ToProblem();
    }
}
