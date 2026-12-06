using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.Shared;

/// <summary>
/// One dish of a menu in every menu answer, with <paramref name="MaxPerOrder"/>, the most one order may hold of it
/// (R29, D61), so the student's cart stops there with no rule of its own.
/// </summary>
public sealed record MenuEntryResponse(Guid Id, Guid MenuItemId, int PortionsTotal, int PortionsLeft, int MaxPerOrder)
{
    public static MenuEntryResponse From(DailyMenuEntry entry, int sharePercent)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new(entry.Id, entry.MenuItemId, entry.PortionsTotal, entry.PortionsLeft, entry.MaxPerOrder(sharePercent));
    }
}
