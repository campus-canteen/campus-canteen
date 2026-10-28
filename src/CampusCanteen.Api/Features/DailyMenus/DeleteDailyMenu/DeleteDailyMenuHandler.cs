using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

/// <summary>Deletes a menu. R14: not once its order cutoff has passed, and not when it has orders.</summary>
public sealed class DeleteDailyMenuHandler(
    IDailyMenuRepository dailyMenus,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<DeleteDailyMenuCommand>
{
    public async Task<Result> HandleAsync(DeleteDailyMenuCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var menu = await dailyMenus.GetByIdAsync(command.Id, cancellationToken);
        if (menu.IsFailure)
        {
            return menu.Error;
        }

        if (clock.IsPastCutoff(menu.Value.Date))
        {
            return DailyMenuErrors.Locked(menu.Value.Date);
        }

        if (menu.Value.HasOrders)
        {
            return DailyMenuErrors.InUse(menu.Value.Id);
        }

        var deleted = await dailyMenus.DeleteAsync(command.Id, cancellationToken);
        if (deleted.IsFailure)
        {
            return deleted.Error;
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
