using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public sealed class GetMenuItemByIdHandler(IMenuItemRepository menuItems)
    : IQueryHandler<GetMenuItemByIdQuery, GetMenuItemByIdResponse>
{
    public async Task<Result<GetMenuItemByIdResponse>> HandleAsync(GetMenuItemByIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var item = await menuItems.GetByIdAsync(query.Id, cancellationToken);
        return item.IsSuccess ? GetMenuItemByIdResponse.From(item.Value) : item.Error;
    }
}
