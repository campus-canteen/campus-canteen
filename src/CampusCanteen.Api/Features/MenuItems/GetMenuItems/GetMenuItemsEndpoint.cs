using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public static class GetMenuItemsEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", HandleAsync).WithName("GetMenuItems");
    }

    private static async Task<IResult> HandleAsync(string? category, bool? isActive, IMenuItemRepository repository, CancellationToken cancellationToken)
    {
        var items = await repository.GetAllAsync(cancellationToken);
        var filtered = items.Where(item =>
            (category is null || string.Equals(item.Category, category, StringComparison.OrdinalIgnoreCase)) &&
            (!isActive.HasValue || item.IsActive == isActive.Value));
        return TypedResults.Ok(GetMenuItemsResponse.From(filtered));
    }
}
