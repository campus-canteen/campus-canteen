using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.Shared;

/// <summary>
/// One pickup window in a publish or update request of a daily menu (times in canteen local time). A value type on
/// purpose: a <c>null</c> element in <c>slots</c> then fails JSON binding (400) instead of throwing in <see cref="ToDomain"/> (500).
/// </summary>
public readonly record struct PickupSlotRequest(TimeOnly Start, TimeOnly End, int Capacity)
{
    public NewPickupSlot ToDomain() => new(Start, End, Capacity);
}
