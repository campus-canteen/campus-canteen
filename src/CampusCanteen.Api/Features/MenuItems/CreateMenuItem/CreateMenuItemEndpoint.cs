using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Domain.MenuItems;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

/// <summary><c>POST /api/v1/menu-items</c>: issue #7 (README §7).</summary>
public static class CreateMenuItemEndpoint
{
    public const string Name = "CreateMenuItem";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", HandleAsync).WithName(Name);

    private static async Task<Results<CreatedAtRoute<CreateMenuItemResponse>, ProblemHttpResult>> HandleAsync(
        CreateMenuItemRequest request,
        IMenuItemRepository repository,
        CancellationToken cancellationToken)
    {
        var price = Price.Create(request.Price);
        if (price.IsFailure)
        {
            return price.Error.ToProblem();
        }

        var item = MenuItem.Create(Guid.NewGuid(), request.Name ?? string.Empty, request.Category ?? string.Empty, price.Value);
        if (item.IsFailure)
        {
            return item.Error.ToProblem();
        }

        var added = await repository.AddAsync(item.Value, cancellationToken);
        if (added.IsFailure)
        {
            return added.Error.ToProblem();
        }

        return TypedResults.CreatedAtRoute(
            CreateMenuItemResponse.From(added.Value),
            GetMenuItemByIdEndpoint.Name,
            new { id = added.Value.Id });
    }
}
