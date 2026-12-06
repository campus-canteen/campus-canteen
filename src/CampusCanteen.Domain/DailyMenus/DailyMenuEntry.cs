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

    public int PortionsTotal { get; private set; }

    /// <summary>Always in <c>[0, PortionsTotal]</c> (R4).</summary>
    public int PortionsLeft { get; private set; }

    public int PortionsReserved => PortionsTotal - PortionsLeft;

    /// <summary>
    /// R29 (D61): the most portions of this dish one order may hold, <c>max(1, floor(sharePercent / 100 × PortionsTotal))</c>.
    /// It follows the total, so a manager's change of portions (R14) changes it too.
    /// </summary>
    public int MaxPerOrder(int sharePercent) => Math.Max(1, PortionsTotal * sharePercent / 100);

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

        return new DailyMenuEntry(Guid.CreateVersion7(), input.MenuItemId, input.PortionsTotal, input.PortionsTotal);
    }

    /// <summary>Checks a new total without changing anything, so <see cref="DailyMenu.Update"/> can stay all-or-nothing.</summary>
    internal Result CanChangeTotal(int portionsTotal)
    {
        if (portionsTotal <= 0)
        {
            return DailyMenuErrors.InvalidPortions(MenuItemId);
        }

        if (portionsTotal < PortionsReserved)
        {
            return DailyMenuErrors.BelowReserved;
        }

        return Result.Success();
    }

    /// <summary>
    /// Changes the total in place and keeps the reservations. In place on purpose: EF Core keeps tracking this same
    /// instance (README §9.2). Call only after <see cref="CanChangeTotal"/> succeeded.
    /// </summary>
    internal void ChangeTotal(int portionsTotal)
    {
        if (CanChangeTotal(portionsTotal).IsFailure)
        {
            throw new InvalidOperationException("ChangeTotal called with a total that CanChangeTotal rejects.");
        }

        var reserved = PortionsReserved;
        PortionsTotal = portionsTotal;
        PortionsLeft = portionsTotal - reserved;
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
