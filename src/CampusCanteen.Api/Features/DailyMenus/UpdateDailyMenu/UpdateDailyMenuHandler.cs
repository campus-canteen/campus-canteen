using System.Globalization;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.Waitlists.Shared;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

/// <summary>
/// Changes a menu's dishes and slots. R14: locked once the order cutoff of its date has passed, and never below what is
/// ordered (domain). R9: dishes newly added to the menu must exist and be active; dishes already on it may stay.
/// A sold-out dish given more portions tells the students waiting for it, in the same save (D70), as the audit entry (R45).
/// </summary>
public sealed class UpdateDailyMenuHandler(
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems,
    WaitlistNotifier waitlist,
    AuditTrail audit,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    IOptions<CanteenOptions> options) : ICommandHandler<UpdateDailyMenuCommand, UpdateDailyMenuResponse>
{
    public async Task<Result<UpdateDailyMenuResponse>> HandleAsync(UpdateDailyMenuCommand command, CancellationToken cancellationToken)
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

        var newDishes = command.Entries.Where(input => !menu.Value.Entries.Any(entry => entry.MenuItemId == input.MenuItemId));
        var dishes = await DishAvailability.CheckAsync(menuItems, newDishes, cancellationToken);
        if (dishes.IsFailure)
        {
            return dishes.Error;
        }

        var soldOut = WaitlistNotifier.SoldOut(menu.Value);
        var updated = menu.Value.Update(command.Entries, command.Slots);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await waitlist.NotifyDishesBackAsync(menu.Value, soldOut, clock.UtcNow, cancellationToken);
        await audit.RecordAsync(
            new NewAuditEntry(command.ByAccountId, AuditAction.MenuChanged, menu.Value.Id)
            {
                TargetLabel = menu.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            },
            cancellationToken);
        return await SaveAsync(menu.Value, cancellationToken);
    }

    private async Task<Result<UpdateDailyMenuResponse>> SaveAsync(DailyMenu menu, CancellationToken cancellationToken)
    {
        var stored = await dailyMenus.UpdateAsync(menu, cancellationToken);
        if (stored.IsFailure)
        {
            return stored.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? UpdateDailyMenuResponse.From(stored.Value, options.Value.MaxShareOfDishPercent) : saved.Error;
    }
}
