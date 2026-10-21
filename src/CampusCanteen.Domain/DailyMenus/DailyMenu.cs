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

    public Guid Id { get; }

    public DateOnly Date { get; }

    public IReadOnlyList<DailyMenuEntry> Entries => _entries.AsReadOnly();

    public IReadOnlyList<PickupSlot> Slots => _slots.AsReadOnly();

    /// <summary>
    /// Publishes a menu for <paramref name="date"/> (R9, in-aggregate part). <paramref name="today"/> is the canteen's
    /// local date, supplied by the caller from <c>TimeProvider</c>. "One menu per date" needs all menus and is enforced
    /// by the repository.
    /// </summary>
    public static Result<DailyMenu> Publish(
        DateOnly date,
        IEnumerable<NewMenuEntry> entries,
        IEnumerable<NewPickupSlot> slots,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(slots);

        if (date == default)
        {
            return DailyMenuErrors.DateRequired;
        }

        if (date < today)
        {
            return DailyMenuErrors.DateInPast;
        }

        var entryInputs = entries.ToList();
        var slotInputs = slots.ToList();
        var shape = ValidateShape(entryInputs, slotInputs);
        if (shape.IsFailure)
        {
            return shape.Error;
        }

        var newEntries = new List<DailyMenuEntry>(entryInputs.Count);
        foreach (var input in entryInputs)
        {
            var entry = DailyMenuEntry.Create(input);
            if (entry.IsFailure)
            {
                return entry.Error;
            }

            newEntries.Add(entry.Value);
        }

        var newSlots = new List<PickupSlot>(slotInputs.Count);
        foreach (var input in slotInputs)
        {
            var slot = PickupSlot.Create(input);
            if (slot.IsFailure)
            {
                return slot.Error;
            }

            newSlots.Add(slot.Value);
        }

        return new DailyMenu(Guid.NewGuid(), date, newEntries, newSlots);
    }

    /// <summary>
    /// Replaces the dishes and slots. Existing dishes (matched by menu item) and slots (matched by start time) keep
    /// their id and their reservations. All-or-nothing: on any error the menu is left unchanged.
    /// </summary>
    public Result Update(IEnumerable<NewMenuEntry> entries, IEnumerable<NewPickupSlot> slots)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(slots);

        var entryInputs = entries.ToList();
        var slotInputs = slots.ToList();
        var shape = ValidateShape(entryInputs, slotInputs);
        if (shape.IsFailure)
        {
            return shape.Error;
        }

        var removesOrderedDish = _entries.Any(e => e.PortionsReserved > 0 && entryInputs.All(i => i.MenuItemId != e.MenuItemId));
        var removesBookedSlot = _slots.Any(s => s.Booked > 0 && slotInputs.All(i => i.Start != s.Window.Start));
        if (removesOrderedDish || removesBookedSlot)
        {
            return DailyMenuErrors.InUse(Id);
        }

        var newEntries = new List<DailyMenuEntry>(entryInputs.Count);
        foreach (var input in entryInputs)
        {
            var existing = _entries.Find(e => e.MenuItemId == input.MenuItemId);
            var entry = existing is null ? DailyMenuEntry.Create(input) : existing.WithTotal(input.PortionsTotal);
            if (entry.IsFailure)
            {
                return entry.Error;
            }

            newEntries.Add(entry.Value);
        }

        var newSlots = new List<PickupSlot>(slotInputs.Count);
        foreach (var input in slotInputs)
        {
            var existing = _slots.Find(s => s.Window.Start == input.Start);
            var slot = existing is null ? PickupSlot.Create(input) : existing.With(input);
            if (slot.IsFailure)
            {
                return slot.Error;
            }

            newSlots.Add(slot.Value);
        }

        _entries = newEntries;
        _slots = newSlots;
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

        if (slots.Select(s => s.Start).Distinct().Count() != slots.Count)
        {
            return DailyMenuErrors.DuplicateSlot;
        }

        return Result.Success();
    }
}
