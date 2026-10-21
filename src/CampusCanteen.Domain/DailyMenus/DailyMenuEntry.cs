namespace CampusCanteen.Domain.DailyMenus;

/// <summary>
/// One dish on one daily menu with its portion stock: the join entity of the DailyMenu ↔ MenuItem many-to-many.
/// Created and changed only through <see cref="DailyMenu"/>.
/// </summary>
public sealed class DailyMenuEntry
{
    private DailyMenuEntry(Guid id, Guid menuItemId, int portionsTotal, int portionsLeft)
    {
        Id = id;
        MenuItemId = menuItemId;
        PortionsTotal = portionsTotal;
        PortionsLeft = portionsLeft;
    }

    public Guid Id { get; }

    public Guid MenuItemId { get; }

    /// <summary>Fixed for the life of this instance: a new total yields a new instance (<see cref="WithTotal"/>).</summary>
    public int PortionsTotal { get; }

    /// <summary>Always in <c>[0, PortionsTotal]</c> (R4).</summary>
    public int PortionsLeft { get; private set; }

    public int PortionsReserved => PortionsTotal - PortionsLeft;

    internal static Result<DailyMenuEntry> Create(NewMenuEntry input)
    {
        if (input.MenuItemId == Guid.Empty)
        {
            return DailyMenuErrors.MenuItemRequired;
        }

        if (input.PortionsTotal <= 0)
        {
            return DailyMenuErrors.InvalidPortions(input.MenuItemId);
        }

        return new DailyMenuEntry(Guid.NewGuid(), input.MenuItemId, input.PortionsTotal, input.PortionsTotal);
    }

    /// <summary>The same entry (same id, same reservations) with a new total; the current entry is not changed.</summary>
    internal Result<DailyMenuEntry> WithTotal(int portionsTotal)
    {
        if (portionsTotal <= 0)
        {
            return DailyMenuErrors.InvalidPortions(MenuItemId);
        }

        if (portionsTotal < PortionsReserved)
        {
            return DailyMenuErrors.BelowReserved;
        }

        return new DailyMenuEntry(Id, MenuItemId, portionsTotal, portionsTotal - PortionsReserved);
    }

    internal Result Reserve(int quantity)
    {
        if (quantity <= 0)
        {
            return DailyMenuErrors.InvalidQuantity;
        }

        if (quantity > PortionsLeft)
        {
            return DailyMenuErrors.SoldOut(MenuItemId);
        }

        PortionsLeft -= quantity;
        return Result.Success();
    }

    internal Result Release(int quantity)
    {
        if (quantity <= 0)
        {
            return DailyMenuErrors.InvalidQuantity;
        }

        if (quantity > PortionsReserved)
        {
            return DailyMenuErrors.ReleaseExceedsReserved;
        }

        PortionsLeft += quantity;
        return Result.Success();
    }
}
