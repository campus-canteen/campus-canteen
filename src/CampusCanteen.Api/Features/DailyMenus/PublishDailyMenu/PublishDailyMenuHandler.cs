using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

/// <summary>
/// Publishes a menu (R9). Order of checks: the menu's own rules (domain), then its dishes (exist, active), then one
/// menu per date (repository), so each request gets the most specific error first.
/// </summary>
public sealed class PublishDailyMenuHandler(
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems,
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

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? PublishDailyMenuResponse.From(added.Value, options.Value.MaxShareOfDishPercent) : saved.Error;
    }
}
