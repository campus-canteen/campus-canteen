using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.Shared;

public sealed record PickupSlotResponse(Guid Id, TimeOnly Start, TimeOnly End, int Capacity, int Booked)
{
    /// <summary>A menu's slots in time order: the database keeps no order for them, and clients show them by time.</summary>
    public static IReadOnlyList<PickupSlotResponse> ListFrom(IEnumerable<PickupSlot> slots) =>
        slots.OrderBy(slot => slot.Window.Start).Select(From).ToArray();

    public static PickupSlotResponse From(PickupSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        return new(slot.Id, slot.Window.Start, slot.Window.End, slot.Capacity, slot.Booked);
    }
}
