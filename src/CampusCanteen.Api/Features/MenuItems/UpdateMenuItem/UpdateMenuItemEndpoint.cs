using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public static class UpdateMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPut("/{id:guid}", HandleAsync).WithName("UpdateMenuItem");
    }

    private static async Task<IResult> HandleAsync(Guid id, UpdateMenuItemRequest request, IMenuItemRepository repository, CancellationToken cancellationToken)
    {
        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing.IsFailure) return existing.Error.ToProblem();
        var price = Price.Create(request.Price);
        if (price.IsFailure) return price.Error.ToProblem();
        var update = existing.Value.Update(request.Name ?? string.Empty, request.Category ?? string.Empty, price.Value);
        if (update.IsFailure) return update.Error.ToProblem();
        if (request.IsActive) existing.Value.Activate(); else existing.Value.Deactivate();
        var result = await repository.UpdateAsync(existing.Value, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(UpdateMenuItemResponse.From(result.Value)) : result.Error.ToProblem();
    }
}
