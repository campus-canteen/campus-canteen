using CampusCanteen.Api.Features.DailyMenus.Shared;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public sealed record PublishDailyMenuRequest(
    DateOnly Date,
    IReadOnlyList<MenuEntryRequest>? Entries,
    IReadOnlyList<PickupSlotRequest>? Slots)
{
    public PublishDailyMenuCommand ToCommand(Guid byAccountId) => new(
        Date,
        (Entries ?? []).Select(entry => entry.ToDomain()).ToList(),
        (Slots ?? []).Select(slot => slot.ToDomain()).ToList())
    { ByAccountId = byAccountId };
}
