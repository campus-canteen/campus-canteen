using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

public static class DeleteMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapDelete("/{id:guid}", HandleAsync).WithName("DeleteMenuItem");
    }

    private static async Task<IResult> HandleAsync(Guid id, IMenuItemRepository repository, CancellationToken cancellationToken)
    {
        var result = await repository.DeleteAsync(id, cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
