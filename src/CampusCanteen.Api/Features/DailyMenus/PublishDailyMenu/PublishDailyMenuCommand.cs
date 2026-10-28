using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public sealed record PublishDailyMenuCommand(
    DateOnly Date,
    IReadOnlyList<NewMenuEntry> Entries,
    IReadOnlyList<NewPickupSlot> Slots);
