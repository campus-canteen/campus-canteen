namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public sealed record PublishDailyMenuRequest(
    DateOnly Date,
    IReadOnlyList<DailyMenuEntryRequest>? Entries,
    IReadOnlyList<PickupSlotRequest>? Slots);

public sealed record DailyMenuEntryRequest(Guid MenuItemId, int PortionsTotal);
public sealed record PickupSlotRequest(TimeOnly Start, TimeOnly End, int Capacity);
