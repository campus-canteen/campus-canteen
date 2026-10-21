using CampusCanteen.Api.Features.DailyMenus.Shared;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public sealed record PublishDailyMenuRequest(
    DateOnly Date,
    IReadOnlyList<MenuEntryRequest>? Entries,
    IReadOnlyList<PickupSlotRequest>? Slots);
