using CampusCanteen.Domain.MenuItems;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

/// <summary><c>GET /api/v1/menu-items?category=&amp;isActive=</c>: issue #9 (README §7).</summary>
public static class GetMenuItemsEndpoint
{
    public const string Name = "GetMenuItems";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync).WithName(Name);

    private static async Task<Ok<GetMenuItemsResponse>> HandleAsync(
        [AsParameters] GetMenuItemsRequest request,
        IMenuItemRepository repository,
        CancellationToken cancellationToken)
    {
        var items = await repository.GetAllAsync(cancellationToken);

        // Categories are stored trimmed (MenuItem), so the filter is trimmed too; an empty "?category=" means no filter.
        var category = request.Category?.Trim();
        var filtered = items.Where(item =>
            (string.IsNullOrEmpty(category) || string.Equals(item.Category, category, StringComparison.OrdinalIgnoreCase))
            && (request.IsActive is null || item.IsActive == request.IsActive));

        return TypedResults.Ok(GetMenuItemsResponse.From(filtered));
    }
}
