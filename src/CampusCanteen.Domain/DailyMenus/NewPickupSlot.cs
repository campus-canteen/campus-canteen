namespace CampusCanteen.Domain.DailyMenus;

/// <summary>Input for one pickup window on a menu. The <see cref="DailyMenu"/> root validates it and creates the slot.</summary>
public sealed record NewPickupSlot(TimeOnly Start, TimeOnly End, int Capacity);
