using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public sealed record UpdateDailyMenuRequest(
    IReadOnlyList<DailyMenuEntryRequest>? Entries,
    IReadOnlyList<PickupSlotRequest>? Slots);
