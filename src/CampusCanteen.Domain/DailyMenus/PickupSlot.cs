namespace CampusCanteen.Domain.DailyMenus;

/// <summary>A pickup window of a daily menu with its order capacity (R3). Created and changed only through <see cref="DailyMenu"/>.</summary>
public sealed class PickupSlot
{
    private PickupSlot(Guid id, PickupWindow window, int capacity, int booked)
    {
        Id = id;
        Window = window;
        Capacity = capacity;
        Booked = booked;
    }

    public Guid Id { get; }

    public PickupWindow Window { get; }

    public int Capacity { get; }

    /// <summary>Always in <c>[0, Capacity]</c> (R3).</summary>
    public int Booked { get; private set; }

    internal static Result<PickupSlot> Create(NewPickupSlot input) =>
        Build(Guid.NewGuid(), input, booked: 0);

    /// <summary>The same slot (same id, same bookings) with a new window end and capacity; the current slot is not changed.</summary>
    internal Result<PickupSlot> With(NewPickupSlot input) =>
        Build(Id, input, Booked);

    internal Result Book()
    {
        if (Booked >= Capacity)
        {
            return DailyMenuErrors.SlotFull;
        }

        Booked++;
        return Result.Success();
    }

    internal Result Release()
    {
        if (Booked == 0)
        {
            return DailyMenuErrors.ReleaseExceedsReserved;
        }

        Booked--;
        return Result.Success();
    }

    private static Result<PickupSlot> Build(Guid id, NewPickupSlot input, int booked)
    {
        var window = PickupWindow.Create(input.Start, input.End);
        if (window.IsFailure)
        {
            return window.Error;
        }

        if (input.Capacity <= 0)
        {
            return DailyMenuErrors.InvalidCapacity;
        }

        if (input.Capacity < booked)
        {
            return DailyMenuErrors.BelowReserved;
        }

        return new PickupSlot(id, window.Value, input.Capacity, booked);
    }
}
