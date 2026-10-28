using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

public sealed class DeleteMenuItemHandler(
    IMenuItemRepository menuItems,
    IDailyMenuRepository dailyMenus,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteMenuItemCommand>
{
    public async Task<Result> HandleAsync(DeleteMenuItemCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // R13: a dish that is on a menu can only be deactivated.
        if (await dailyMenus.IsMenuItemUsedAsync(command.Id, cancellationToken))
        {
            return MenuItemErrors.InUse;
        }

        var deleted = await menuItems.DeleteAsync(command.Id, cancellationToken);
        if (deleted.IsFailure)
        {
            return deleted.Error;
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
