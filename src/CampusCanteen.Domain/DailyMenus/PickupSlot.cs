using System.Diagnostics.CodeAnalysis;

namespace CampusCanteen.Domain.DailyMenus;

/// <summary>A pickup window of a daily menu with its order capacity (R3). Created and changed only through <see cref="DailyMenu"/>.</summary>
public sealed class PickupSlot
{
    private PickupSlot(Guid id, PickupWindow window, int capacity)
    {
        Id = id;
        Window = window;
        Capacity = capacity;
    }

    // For EF Core materialisation only: EF sets Window (a complex property) and Booked right after.
    [ExcludeFromCodeCoverage(Justification = "Called only by EF Core; exercised by the integration tests (README §11).")]
    private PickupSlot(Guid id, int capacity)
    {
        Id = id;
        Window = null!;
        Capacity = capacity;
    }

    public Guid Id { get; }

    public PickupWindow Window { get; private set; }

    public int Capacity { get; private set; }

    /// <summary>Always in <c>[0, Capacity]</c> (R3).</summary>
    public int Booked { get; private set; }

    internal static Result<PickupSlot> Create(NewPickupSlot input)
    {
        var window = Validate(input, booked: 0);
        if (window.IsFailure)
        {
            return window.Error;
        }

        return new PickupSlot(Guid.CreateVersion7(), window.Value, input.Capacity);
    }

    /// <summary>
    /// Checks a new window and capacity without changing anything, so <see cref="DailyMenu.Update"/> can stay
    /// all-or-nothing. On success it returns the validated window to pass to <see cref="Change"/>.
    /// </summary>
    internal Result<PickupWindow> CanChange(NewPickupSlot input) => Validate(input, Booked);

    /// <summary>
    /// Changes window and capacity in place and keeps the bookings. In place on purpose: EF Core keeps tracking this
    /// same instance (README §9.2). Call only with a window returned by <see cref="CanChange"/>.
    /// </summary>
    internal void Change(PickupWindow window, int capacity)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (capacity <= 0 || capacity < Booked)
        {
            throw new InvalidOperationException("Change called with a capacity that CanChange rejects.");
        }

        Window = window;
        Capacity = capacity;
    }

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
            return DailyMenuErrors.SlotNotBooked;
        }

        Booked--;
        return Result.Success();
    }

    private static Result<PickupWindow> Validate(NewPickupSlot input, int booked)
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

        return window.Value;
    }
}
