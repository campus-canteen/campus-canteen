using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public sealed record PublishDailyMenuResponse(
    Guid Id,
    DateOnly Date,
    IReadOnlyList<MenuEntryResponse> Entries,
    IReadOnlyList<PickupSlotResponse> Slots)
{
    public static PublishDailyMenuResponse From(DailyMenu menu, int sharePercent)
    {
        ArgumentNullException.ThrowIfNull(menu);
        return new(
            menu.Id,
            menu.Date,
            menu.Entries.Select(entry => MenuEntryResponse.From(entry, sharePercent)).ToArray(),
            PickupSlotResponse.ListFrom(menu.Slots));
    }
}
