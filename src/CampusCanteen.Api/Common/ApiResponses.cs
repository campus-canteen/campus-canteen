using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Common;

public sealed record MenuItemResponse(Guid Id, string Name, string Category, decimal Price, bool IsActive)
{
    public static MenuItemResponse From(MenuItem item) =>
        new(item.Id, item.Name, item.Category, item.Price.Amount, item.IsActive);
}

public sealed record DailyMenuEntryResponse(Guid Id, Guid MenuItemId, int PortionsTotal, int PortionsLeft)
{
    public static DailyMenuEntryResponse From(DailyMenuEntry entry) =>
        new(entry.Id, entry.MenuItemId, entry.PortionsTotal, entry.PortionsLeft);
}

public sealed record PickupSlotResponse(Guid Id, TimeOnly Start, TimeOnly End, int Capacity, int Booked)
{
    public static PickupSlotResponse From(PickupSlot slot) =>
        new(slot.Id, slot.Window.Start, slot.Window.End, slot.Capacity, slot.Booked);
}

public sealed record DailyMenuResponse(
    Guid Id,
    DateOnly Date,
    IReadOnlyList<DailyMenuEntryResponse> Entries,
    IReadOnlyList<PickupSlotResponse> Slots)
{
    public static DailyMenuResponse From(DailyMenu menu) =>
        new(
            menu.Id,
            menu.Date,
            menu.Entries.Select(DailyMenuEntryResponse.From).ToArray(),
            menu.Slots.Select(PickupSlotResponse.From).ToArray());
}
