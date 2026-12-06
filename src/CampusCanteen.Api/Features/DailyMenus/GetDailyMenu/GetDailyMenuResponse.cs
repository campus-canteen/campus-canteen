using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;

public sealed record GetDailyMenuResponse(
    Guid Id,
    DateOnly Date,
    IReadOnlyList<MenuEntryResponse> Entries,
    IReadOnlyList<PickupSlotResponse> Slots)
{
    public static GetDailyMenuResponse From(DailyMenu menu, int sharePercent)
    {
        ArgumentNullException.ThrowIfNull(menu);
        return new(
            menu.Id,
            menu.Date,
            menu.Entries.Select(entry => MenuEntryResponse.From(entry, sharePercent)).ToArray(),
            PickupSlotResponse.ListFrom(menu.Slots));
    }
}
