using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

/// <summary><c>PUT /api/v1/menu-items/{id}</c>: issue #10 (README §7).</summary>
public static class UpdateMenuItemEndpoint
{
    public const string Name = "UpdateMenuItem";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}", HandleAsync).WithName(Name);

    private static async Task<Results<Ok<UpdateMenuItemResponse>, ProblemHttpResult>> HandleAsync(
        Guid id,
        UpdateMenuItemRequest request,
        IMenuItemRepository repository,
        CancellationToken cancellationToken)
    {
        var item = await repository.GetByIdAsync(id, cancellationToken);
        if (item.IsFailure)
        {
            return item.Error.ToProblem();
        }

        var price = Price.Create(request.Price);
        if (price.IsFailure)
        {
            return price.Error.ToProblem();
        }

        var updated = item.Value.Update(request.Name ?? string.Empty, request.Category ?? string.Empty, price.Value);
        if (updated.IsFailure)
        {
            return updated.Error.ToProblem();
        }

        if (request.IsActive == true)
        {
            item.Value.Activate();
        }
        else if (request.IsActive == false)
        {
            item.Value.Deactivate();
        }

        var saved = await repository.UpdateAsync(item.Value, cancellationToken);

        return saved.IsSuccess
            ? TypedResults.Ok(UpdateMenuItemResponse.From(saved.Value))
            : saved.Error.ToProblem();
    }
}
