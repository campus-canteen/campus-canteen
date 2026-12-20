using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

/// <summary>Deletes a dish no menu holds (R13). The audit log keeps its name, so the entry still reads once it is gone (R45).</summary>
public sealed class DeleteMenuItemHandler(
    IMenuItemRepository menuItems,
    IDailyMenuRepository dailyMenus,
    AuditTrail audit,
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

        var dish = await menuItems.GetByIdAsync(command.Id, cancellationToken);
        if (dish.IsFailure)
        {
            return dish.Error;
        }

        var deleted = await menuItems.DeleteAsync(command.Id, cancellationToken);
        if (deleted.IsFailure)
        {
            return deleted.Error;
        }

        await audit.RecordAsync(
            new NewAuditEntry(command.ByAccountId, AuditAction.DishDeleted, command.Id) { TargetLabel = dish.Value.Name },
            cancellationToken);

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
