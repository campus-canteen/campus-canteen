using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.Shared;

/// <summary>One pickup window in a publish or update request of a daily menu (times in canteen local time).</summary>
public sealed record PickupSlotRequest(TimeOnly Start, TimeOnly End, int Capacity)
{
    public NewPickupSlot ToDomain() => new(Start, End, Capacity);
}
