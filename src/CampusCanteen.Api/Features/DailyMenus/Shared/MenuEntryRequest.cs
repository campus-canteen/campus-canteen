using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.Shared;

/// <summary>One dish in a publish or update request of a daily menu.</summary>
public sealed record MenuEntryRequest(Guid MenuItemId, int PortionsTotal)
{
    public NewMenuEntry ToDomain() => new(MenuItemId, PortionsTotal);
}
