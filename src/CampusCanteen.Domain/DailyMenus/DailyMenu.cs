namespace CampusCanteen.Domain.DailyMenus;

public sealed class DailyMenu
{
    private readonly List<DailyMenuEntry> _entries;
    private readonly List<PickupSlot> _slots;

    private DailyMenu(Guid id, DateOnly date, IEnumerable<DailyMenuEntry> entries, IEnumerable<PickupSlot> slots)
    {
        Id = id;
        Date = date;
        _entries = entries.ToList();
        _slots = slots.ToList();
    }

    public Guid Id { get; }
    public DateOnly Date { get; private set; }
    public IReadOnlyList<DailyMenuEntry> Entries => _entries.AsReadOnly();
    public IReadOnlyList<PickupSlot> Slots => _slots.AsReadOnly();

    public static Result<DailyMenu> Create(
        Guid id,
        DateOnly date,
        IEnumerable<DailyMenuEntry> entries,
        IEnumerable<PickupSlot> slots,
        DateOnly today)
    {
        if (id == Guid.Empty || date == default)
        {
            return DailyMenuErrors.InvalidDate;
        }

        if (date < today)
        {
            return DailyMenuErrors.DateInPast;
        }

        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(slots);
        var entryList = entries.ToList();
        var slotList = slots.ToList();
        if (entryList.Count == 0) return DailyMenuErrors.EmptyEntries;
        if (slotList.Count == 0) return DailyMenuErrors.EmptySlots;
        if (entryList.Select(e => e.MenuItemId).Distinct().Count() != entryList.Count)
        {
            return DailyMenuErrors.DuplicateItem;
        }

        return new DailyMenu(id, date, entryList, slotList);
    }

    public Result ReservePortions(Guid menuItemId, int quantity)
    {
        var entry = _entries.SingleOrDefault(e => e.MenuItemId == menuItemId);
        return entry is null ? DailyMenuErrors.ItemNotOnMenu(menuItemId) : entry.Reserve(quantity);
    }

    public Result ReleasePortions(Guid menuItemId, int quantity)
    {
        var entry = _entries.SingleOrDefault(e => e.MenuItemId == menuItemId);
        return entry is null ? DailyMenuErrors.ItemNotOnMenu(menuItemId) : entry.Release(quantity);
    }

    public Result BookSlot(TimeOnly start)
    {
        var slot = _slots.SingleOrDefault(s => s.Window.Start == start);
        return slot is null ? DailyMenuErrors.SlotNotFound : slot.Book();
    }

    public Result ReleaseSlot(TimeOnly start)
    {
        var slot = _slots.SingleOrDefault(s => s.Window.Start == start);
        return slot is null ? DailyMenuErrors.SlotNotFound : slot.Release();
    }

    public Result Update(IEnumerable<DailyMenuEntry> entries, IEnumerable<PickupSlot> slots)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(slots);
        var entryList = entries.ToList();
        var slotList = slots.ToList();
        if (entryList.Count == 0) return DailyMenuErrors.EmptyEntries;
        if (slotList.Count == 0) return DailyMenuErrors.EmptySlots;
        if (entryList.Select(e => e.MenuItemId).Distinct().Count() != entryList.Count)
        {
            return DailyMenuErrors.DuplicateItem;
        }

        _entries.Clear();
        _entries.AddRange(entryList);
        _slots.Clear();
        _slots.AddRange(slotList);
        return Result.Success();
    }
}
