namespace CampusCanteen.Domain.DailyMenus;

/// <summary>Input for one dish on a menu. The <see cref="DailyMenu"/> root validates it and creates the entry.</summary>
public sealed record NewMenuEntry(Guid MenuItemId, int PortionsTotal);
