using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public sealed record UpdateDailyMenuCommand(
    Guid Id,
    IReadOnlyList<NewMenuEntry> Entries,
    IReadOnlyList<NewPickupSlot> Slots);
