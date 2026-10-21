using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.Shared;

/// <summary>
/// One dish in a publish or update request of a daily menu. A value type on purpose: a <c>null</c> element in
/// <c>entries</c> then fails JSON binding (400) instead of reaching <see cref="ToDomain"/> as a null reference (500).
/// </summary>
public readonly record struct MenuEntryRequest(Guid MenuItemId, int PortionsTotal)
{
    public NewMenuEntry ToDomain() => new(MenuItemId, PortionsTotal);
}
