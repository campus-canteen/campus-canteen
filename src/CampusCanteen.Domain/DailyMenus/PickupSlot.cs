namespace CampusCanteen.Domain.DailyMenus;

public sealed class PickupSlot
{
    public PickupSlot(Guid id, PickupWindow window, int capacity)
    {
        if (id == Guid.Empty || capacity <= 0)
        {
            throw new ArgumentException("A pickup slot requires a valid Id and positive capacity.");
        }

        Id = id;
        Window = window ?? throw new ArgumentNullException(nameof(window));
        Capacity = capacity;
    }

    public Guid Id { get; }
    public PickupWindow Window { get; private set; }
    public int Capacity { get; private set; }
    public int Booked { get; private set; }

    public Result Book()
    {
        if (Booked >= Capacity)
        {
            return DailyMenuErrors.SlotFull;
        }

        Booked++;
        return Result.Success();
    }

    public Result Release()
    {
        if (Booked == 0)
        {
            return Error.Validation("PickupSlot.InvalidRelease", "A pickup slot cannot have negative bookings.");
        }

        Booked--;
        return Result.Success();
    }

    public Result Update(PickupWindow window, int capacity)
    {
        if (capacity <= 0 || capacity < Booked)
        {
            return Error.Validation("PickupSlot.BelowBooked", "Capacity cannot be below booked places.");
        }

        Window = window ?? throw new ArgumentNullException(nameof(window));
        Capacity = capacity;
        return Result.Success();
    }
}
