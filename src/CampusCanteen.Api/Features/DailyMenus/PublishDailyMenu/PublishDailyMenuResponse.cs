using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public sealed record PublishDailyMenuResponse(
    Guid Id,
    DateOnly Date,
    IReadOnlyList<MenuEntryResponse> Entries,
    IReadOnlyList<PickupSlotResponse> Slots)
{
    public static PublishDailyMenuResponse From(DailyMenu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        return new(
            menu.Id,
            menu.Date,
            menu.Entries.Select(MenuEntryResponse.From).ToArray(),
            menu.Slots.Select(PickupSlotResponse.From).ToArray());
    }
}
