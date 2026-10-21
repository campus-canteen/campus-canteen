using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.Shared;

public sealed record MenuEntryResponse(Guid Id, Guid MenuItemId, int PortionsTotal, int PortionsLeft)
{
    public static MenuEntryResponse From(DailyMenuEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new(entry.Id, entry.MenuItemId, entry.PortionsTotal, entry.PortionsLeft);
    }
}
