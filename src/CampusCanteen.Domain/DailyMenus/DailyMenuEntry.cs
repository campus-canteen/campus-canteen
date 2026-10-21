namespace CampusCanteen.Domain.DailyMenus;

public sealed class DailyMenuEntry
{
    public DailyMenuEntry(Guid id, Guid menuItemId, int portionsTotal)
    {
        if (id == Guid.Empty || menuItemId == Guid.Empty || portionsTotal <= 0)
        {
            throw new ArgumentException("A menu entry requires valid IDs and positive stock.");
        }

        Id = id;
        MenuItemId = menuItemId;
        PortionsTotal = portionsTotal;
        PortionsLeft = portionsTotal;
    }

    public Guid Id { get; }
    public Guid MenuItemId { get; }
    public int PortionsTotal { get; private set; }
    public int PortionsLeft { get; private set; }

    public Result Reserve(int quantity) =>
        quantity > 0 && quantity <= PortionsLeft
            ? ReserveCore(quantity)
            : DailyMenuErrors.SoldOut(MenuItemId);

    public Result Release(int quantity)
    {
        if (quantity <= 0 || PortionsLeft + quantity > PortionsTotal)
        {
            return Error.Validation("DailyMenu.InvalidRelease", "Released portions exceed the original stock.");
        }

        PortionsLeft += quantity;
        return Result.Success();
    }

    public Result UpdateTotal(int portionsTotal)
    {
        var reserved = PortionsTotal - PortionsLeft;
        if (portionsTotal <= 0 || portionsTotal < reserved)
        {
            return Error.Validation("DailyMenu.BelowReserved", "Total portions cannot be below reserved portions.");
        }

        PortionsTotal = portionsTotal;
        PortionsLeft = portionsTotal - reserved;
        return Result.Success();
    }

    private Result ReserveCore(int quantity)
    {
        PortionsLeft -= quantity;
        return Result.Success();
    }
}
