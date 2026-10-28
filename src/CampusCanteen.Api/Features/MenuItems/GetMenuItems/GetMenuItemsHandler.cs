using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public sealed class GetMenuItemsHandler(IMenuItemRepository menuItems)
    : IQueryHandler<GetMenuItemsQuery, GetMenuItemsResponse>
{
    public async Task<Result<GetMenuItemsResponse>> HandleAsync(GetMenuItemsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var items = await menuItems.GetAllAsync(cancellationToken);

        // Categories are stored trimmed (MenuItem), so the filter is trimmed too; an empty "?category=" means no filter.
        var category = query.Category?.Trim();
        var filtered = items.Where(item =>
            (string.IsNullOrEmpty(category) || string.Equals(item.Category, category, StringComparison.OrdinalIgnoreCase))
            && (query.IsActive is null || item.IsActive == query.IsActive));

        return GetMenuItemsResponse.From(filtered);
    }
}
