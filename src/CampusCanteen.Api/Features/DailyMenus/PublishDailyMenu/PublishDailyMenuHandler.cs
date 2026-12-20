using System.Globalization;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

/// <summary>
/// Publishes a menu (R9). Order of checks: the menu's own rules (domain), then its dishes (exist, active), then one
/// menu per date (repository), so each request gets the most specific error first. The audit log keeps its date (R45).
/// </summary>
public sealed class PublishDailyMenuHandler(
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems,
    AuditTrail audit,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    IOptions<CanteenOptions> options) : ICommandHandler<PublishDailyMenuCommand, PublishDailyMenuResponse>
{
    public async Task<Result<PublishDailyMenuResponse>> HandleAsync(PublishDailyMenuCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var menu = DailyMenu.Publish(command.Date, command.Entries, command.Slots, clock.Today);
        if (menu.IsFailure)
        {
            return menu.Error;
        }

        var dishes = await DishAvailability.CheckAsync(menuItems, command.Entries, cancellationToken);
        if (dishes.IsFailure)
        {
            return dishes.Error;
        }

        var added = await dailyMenus.AddAsync(menu.Value, cancellationToken);
        if (added.IsFailure)
        {
            return added.Error;
        }

        await audit.RecordAsync(
            new NewAuditEntry(command.ByAccountId, AuditAction.MenuPublished, added.Value.Id)
            {
                TargetLabel = added.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            },
            cancellationToken);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? PublishDailyMenuResponse.From(added.Value, options.Value.MaxShareOfDishPercent) : saved.Error;
    }
}
