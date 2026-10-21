using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;

public sealed record GetDailyMenuResponse(
    Guid Id,
    DateOnly Date,
    IReadOnlyList<MenuEntryResponse> Entries,
    IReadOnlyList<PickupSlotResponse> Slots)
{
    public static GetDailyMenuResponse From(DailyMenu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        return new(
            menu.Id,
            menu.Date,
            menu.Entries.Select(MenuEntryResponse.From).ToArray(),
            menu.Slots.Select(PickupSlotResponse.From).ToArray());
    }
}
