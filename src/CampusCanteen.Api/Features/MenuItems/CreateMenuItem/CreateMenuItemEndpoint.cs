using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public static class CreateMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", HandleAsync).WithName("CreateMenuItem");
    }

    private static async Task<IResult> HandleAsync(
        CreateMenuItemRequest request,
        IMenuItemRepository repository,
        CancellationToken cancellationToken)
    {
        var price = Price.Create(request.Price);
        if (price.IsFailure) return price.Error.ToProblem();
        var item = MenuItem.Create(Guid.NewGuid(), request.Name ?? string.Empty, request.Category ?? string.Empty, price.Value);
        if (item.IsFailure) return item.Error.ToProblem();
        var result = await repository.AddAsync(item.Value, cancellationToken);
        if (result.IsFailure) return result.Error.ToProblem();
        return TypedResults.Created($"/api/v1/menu-items/{result.Value.Id}", CreateMenuItemResponse.From(result.Value));
    }
}
