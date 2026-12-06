using System.Diagnostics.CodeAnalysis;

using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Domain.DailyMenus;

/// <summary>
/// The menu of one date: its dishes with portion stock and its pickup slots (aggregate root).
/// Entries and slots are created and changed only through this class, so its invariants always hold.
/// </summary>
public sealed class DailyMenu
{
    // Not readonly: Update swaps in new lists instead of clearing the current ones, so a reader that is enumerating
    // Entries or Slots at the same moment keeps a consistent view (D19).
    private List<DailyMenuEntry> _entries;
    private List<PickupSlot> _slots;

    private DailyMenu(Guid id, DateOnly date, List<DailyMenuEntry> entries, List<PickupSlot> slots)
    {
        Id = id;
        Date = date;
        _entries = entries;
        _slots = slots;
    }

    // For EF Core materialisation only: EF fills _entries and _slots through the fields afterwards.
    [ExcludeFromCodeCoverage(Justification = "Called only by EF Core; exercised by the integration tests (README §11).")]
    private DailyMenu(Guid id, DateOnly date)
        : this(id, date, [], [])
    {
    }

    public Guid Id { get; }

    public DateOnly Date { get; }

    public IReadOnlyList<DailyMenuEntry> Entries => _entries.AsReadOnly();

    public IReadOnlyList<PickupSlot> Slots => _slots.AsReadOnly();

    /// <summary>True once any portion is reserved or any slot is booked: the menu then has orders (R14).</summary>
    public bool HasOrders => _entries.Exists(e => e.PortionsReserved > 0) || _slots.Exists(s => s.Booked > 0);

    /// <summary>
    /// Publishes a menu for <paramref name="date"/> with a new, time-ordered id (R9 in-aggregate part, D21).
    /// <paramref name="today"/> is the canteen's local date, supplied by the caller from <c>TimeProvider</c>. Rules that
    /// need other data (one menu per date, dishes that exist and are active) are checked by the handler and repository.
    /// </summary>
    public static Result<DailyMenu> Publish(
        DateOnly date,
        IEnumerable<NewMenuEntry> entries,
        IEnumerable<NewPickupSlot> slots,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(slots);

        var entryInputs = entries.ToList();
        var slotInputs = slots.ToList();
        var valid = ValidatePublish(date, today, entryInputs, slotInputs);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var newEntries = ResultList.CreateAll(entryInputs, DailyMenuEntry.Create);
        if (newEntries.IsFailure)
        {
            return newEntries.Error;
        }

        var newSlots = ResultList.CreateAll(slotInputs, PickupSlot.Create);
        if (newSlots.IsFailure)
        {
            return newSlots.Error;
        }

        return new DailyMenu(Guid.CreateVersion7(), date, [.. newEntries.Value], [.. newSlots.Value]);
    }

    /// <summary>
    /// Replaces the dishes and slots. Existing dishes (matched by menu item) and slots (matched by start time) are
    /// changed in place, so they keep their id, their reservations and their identity for EF Core (README §9.2); new
    /// ones are added and missing ones are dropped. All-or-nothing: every change is planned and validated before any
    /// is applied, so on any error the menu is left exactly as it was.
    /// </summary>
    public Result Update(IEnumerable<NewMenuEntry> entries, IEnumerable<NewPickupSlot> slots)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(slots);

        var entryInputs = entries.ToList();
        var slotInputs = slots.ToList();
        var valid = ValidateUpdate(entryInputs, slotInputs);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var entryChanges = ResultList.CreateAll(entryInputs, PlanEntry);
        if (entryChanges.IsFailure)
        {
            return entryChanges.Error;
        }

        var slotChanges = ResultList.CreateAll(slotInputs, PlanSlot);
        if (slotChanges.IsFailure)
        {
            return slotChanges.Error;
        }

        Apply(entryChanges.Value, slotChanges.Value);
        return Result.Success();
    }

    public Result ReservePortions(Guid menuItemId, int quantity)
    {
        var entry = _entries.Find(e => e.MenuItemId == menuItemId);
        return entry is null ? DailyMenuErrors.ItemNotOnMenu(menuItemId) : entry.Reserve(quantity);
    }

    public Result ReleasePortions(Guid menuItemId, int quantity)
    {
        var entry = _entries.Find(e => e.MenuItemId == menuItemId);
        return entry is null ? DailyMenuErrors.ItemNotOnMenu(menuItemId) : entry.Release(quantity);
    }

    /// <summary>
    /// R29 (D61): every line holds at most its dish's <see cref="DailyMenuEntry.MaxPerOrder"/>. A dish that is not on the
    /// menu is left to the menu's own check (<c>DailyMenu.ItemNotOnMenu</c>). Changes nothing.
    /// </summary>
    public Result CheckShare(IEnumerable<(Guid MenuItemId, int Quantity)> lines, int sharePercent)
    {
        ArgumentNullException.ThrowIfNull(lines);

        foreach (var (menuItemId, quantity) in lines)
        {
            var entry = _entries.Find(e => e.MenuItemId == menuItemId);
            if (entry is not null && quantity > entry.MaxPerOrder(sharePercent))
            {
                return OrderErrors.TooManyPortions(menuItemId, entry.MaxPerOrder(sharePercent));
            }
        }

        return Result.Success();
    }

    public Result BookSlot(TimeOnly start)
    {
        var slot = _slots.Find(s => s.Window.Start == start);
        return slot is null ? DailyMenuErrors.SlotNotFound : slot.Book();
    }

    public Result ReleaseSlot(TimeOnly start)
    {
        var slot = _slots.Find(s => s.Window.Start == start);
        return slot is null ? DailyMenuErrors.SlotNotFound : slot.Release();
    }

    private static Result ValidatePublish(DateOnly date, DateOnly today, List<NewMenuEntry> entries, List<NewPickupSlot> slots)
    {
        if (date == default)
        {
            return DailyMenuErrors.DateRequired;
        }

        if (date < today)
        {
            return DailyMenuErrors.DateInPast;
        }

        return ValidateShape(entries, slots);
    }

    private Result ValidateUpdate(List<NewMenuEntry> entries, List<NewPickupSlot> slots)
    {
        var shape = ValidateShape(entries, slots);
        if (shape.IsFailure)
        {
            return shape;
        }

        return RemovesSomethingOrdered(entries, slots) ? DailyMenuErrors.InUse(Id) : Result.Success();
    }

    private static Result ValidateShape(List<NewMenuEntry> entries, List<NewPickupSlot> slots)
    {
        if (entries.Count == 0)
        {
            return DailyMenuErrors.EmptyEntries;
        }

        if (slots.Count == 0)
        {
            return DailyMenuErrors.EmptySlots;
        }

        if (entries.Select(e => e.MenuItemId).Distinct().Count() != entries.Count)
        {
            return DailyMenuErrors.DuplicateItem;
        }

        return slots.Select(s => s.Start).Distinct().Count() != slots.Count
            ? DailyMenuErrors.DuplicateSlot
            : Result.Success();
    }

    /// <summary>R14: a dish with reserved portions or a slot with bookings may not be dropped.</summary>
    private bool RemovesSomethingOrdered(List<NewMenuEntry> entries, List<NewPickupSlot> slots) =>
        _entries.Exists(e => e.PortionsReserved > 0 && entries.TrueForAll(i => i.MenuItemId != e.MenuItemId))
        || _slots.Exists(s => s.Booked > 0 && slots.TrueForAll(i => i.Start != s.Window.Start));

    /// <summary>Plans one dish: a new entry, or a checked new total for the entry already on the menu. Changes nothing.</summary>
    private Result<EntryChange> PlanEntry(NewMenuEntry input)
    {
        var existing = _entries.Find(e => e.MenuItemId == input.MenuItemId);
        if (existing is null)
        {
            var created = DailyMenuEntry.Create(input);
            return created.IsSuccess ? new EntryChange(created.Value, null) : created.Error;
        }

        var check = existing.CanChangeTotal(input.PortionsTotal);
        return check.IsSuccess ? new EntryChange(existing, input.PortionsTotal) : check.Error;
    }

    /// <summary>Plans one slot: a new slot, or a checked new window and capacity for the slot already there. Changes nothing.</summary>
    private Result<SlotChange> PlanSlot(NewPickupSlot input)
    {
        var existing = _slots.Find(s => s.Window.Start == input.Start);
        if (existing is null)
        {
            var created = PickupSlot.Create(input);
            return created.IsSuccess ? new SlotChange(created.Value, null, input.Capacity) : created.Error;
        }

        var window = existing.CanChange(input);
        return window.IsSuccess ? new SlotChange(existing, window.Value, input.Capacity) : window.Error;
    }

    /// <summary>Applies planned changes: kept children are changed in place, then the lists are swapped (D19).</summary>
    private void Apply(IReadOnlyList<EntryChange> entryChanges, IReadOnlyList<SlotChange> slotChanges)
    {
        foreach (var change in entryChanges)
        {
            change.Apply();
        }

        foreach (var change in slotChanges)
        {
            change.Apply();
        }

        _entries = [.. entryChanges.Select(change => change.Entry)];
        _slots = [.. slotChanges.Select(change => change.Slot)];
    }

    /// <param name="NewTotal"><c>null</c> for a new entry, else the validated total of the entry already on the menu.</param>
    private sealed record EntryChange(DailyMenuEntry Entry, int? NewTotal)
    {
        public void Apply()
        {
            if (NewTotal is { } total)
            {
                Entry.ChangeTotal(total);
            }
        }
    }

    /// <param name="NewWindow"><c>null</c> for a new slot, else the validated window of the slot already on the menu.</param>
    private sealed record SlotChange(PickupSlot Slot, PickupWindow? NewWindow, int NewCapacity)
    {
        public void Apply()
        {
            if (NewWindow is not null)
            {
                Slot.Change(NewWindow, NewCapacity);
            }
        }
    }
}
