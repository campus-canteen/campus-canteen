using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Valid menus for arranging handler tests, built through the real domain factory.</summary>
public static class DailyMenuBuilder
{
    public static readonly TimeOnly Noon = new(12, 0);

    /// <summary>A menu on <paramref name="date"/> with 10 portions of each dish and one 12:00 slot for 20.</summary>
    public static DailyMenu On(DateOnly date, params Guid[] dishIds) =>
        DailyMenu.Publish(date, dishIds.Select(id => new NewMenuEntry(id, 10)), [Slot()], date).Value;

    public static NewPickupSlot Slot() => new(Noon, Noon.AddMinutes(15), 20);
}
