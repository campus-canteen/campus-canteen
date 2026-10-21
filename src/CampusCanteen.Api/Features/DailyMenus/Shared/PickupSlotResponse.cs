using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.Shared;

public sealed record PickupSlotResponse(Guid Id, TimeOnly Start, TimeOnly End, int Capacity, int Booked)
{
    public static PickupSlotResponse From(PickupSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        return new(slot.Id, slot.Window.Start, slot.Window.End, slot.Capacity, slot.Booked);
    }
}
