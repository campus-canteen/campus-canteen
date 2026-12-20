using CampusCanteen.Api.Features.DailyMenus.Shared;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

/// <summary>The full new list of dishes and slots. Dishes and slots already on the menu keep their id and reservations.</summary>
public sealed record UpdateDailyMenuRequest(
    IReadOnlyList<MenuEntryRequest>? Entries,
    IReadOnlyList<PickupSlotRequest>? Slots)
{
    public UpdateDailyMenuCommand ToCommand(Guid id, Guid byAccountId) => new(
        id,
        (Entries ?? []).Select(entry => entry.ToDomain()).ToList(),
        (Slots ?? []).Select(slot => slot.ToDomain()).ToList())
    { ByAccountId = byAccountId };
}
