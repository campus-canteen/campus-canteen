namespace CampusCanteen.Domain.Notifications;

/// <summary>
/// One thing a student is told (D70): its kind and the values its text needs, never the text itself (the page writes it
/// in its language, the email in the account's). Written in the same save as the change it reports, so the table is
/// also the outbox the background service sends from. Only the handlers that make the change create one, with values
/// they have already checked, so a wrong value is a bug and throws.
/// </summary>
public sealed class Notification
{
    // The factories and EF Core both use it; the kind's values are set in an initialiser.
    private Notification(Guid id, Guid accountId, NotificationKind kind, DateTime createdAtUtc)
    {
        Id = id;
        AccountId = accountId;
        Kind = kind;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; }

    /// <summary>The student told.</summary>
    public Guid AccountId { get; }

    public NotificationKind Kind { get; }

    public DateTime CreatedAtUtc { get; }

    /// <summary>When the student marked it read; <c>null</c> while unread.</summary>
    public DateTime? ReadAtUtc { get; private set; }

    public NotificationEmailState EmailState { get; private set; }

    /// <summary>How many times sending its email failed.</summary>
    public int EmailAttempts { get; private set; }

    /// <summary>The menu date it is about: the dish back, the reminder, the no-show.</summary>
    public DateOnly? MenuDate { get; private init; }

    /// <summary>The dish back.</summary>
    public Guid? MenuItemId { get; private init; }

    /// <summary>The dish back's name when it came back, as the manager typed it.</summary>
    public string? DishName { get; private init; }

    /// <summary>The order marked a no-show.</summary>
    public Guid? OrderId { get; private init; }

    /// <summary>The money: the top-up credited, by card or at the counter, the balance paid out, or the charge a no-show kept (none for an order paid at the counter).</summary>
    public decimal? Amount { get; private init; }

    public bool IsRead => ReadAtUtc is not null;

    /// <summary>A dish the student waits for has portions again (D70).</summary>
    public static Notification DishBack(Guid studentId, DateOnly menuDate, Guid menuItemId, string dishName, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dishName);
        CheckId(menuItemId, nameof(menuItemId));
        return Create(studentId, NotificationKind.DishBack, nowUtc, new Details { MenuDate = menuDate, MenuItemId = menuItemId, DishName = dishName });
    }

    /// <summary>The day's cutoff is near and the student's cart for it is not ordered (D70).</summary>
    public static Notification CutoffReminder(Guid studentId, DateOnly menuDate, DateTime nowUtc) =>
        Create(studentId, NotificationKind.CutoffReminder, nowUtc, new Details { MenuDate = menuDate });

    /// <summary>A card top-up was credited (D67, D70).</summary>
    public static Notification TopUpCredited(Guid studentId, decimal amount, DateTime nowUtc) =>
        MoneyMoved(studentId, NotificationKind.TopUpCredited, amount, nowUtc);

    /// <summary>The counter added cash to the wallet (R34, R39).</summary>
    public static Notification CounterTopUp(Guid studentId, decimal amount, DateTime nowUtc) =>
        MoneyMoved(studentId, NotificationKind.CounterTopUp, amount, nowUtc);

    /// <summary>The counter paid the whole balance, <paramref name="amount"/>, out in cash (R34, R39).</summary>
    public static Notification CounterPayOut(Guid studentId, decimal amount, DateTime nowUtc) =>
        MoneyMoved(studentId, NotificationKind.CounterPayOut, amount, nowUtc);

    /// <summary>The counter marked an order a no-show; <paramref name="chargeKept"/> is a <c>Wallet</c> order's total (D66).</summary>
    public static Notification NoShowRecorded(Guid studentId, Guid orderId, DateOnly menuDate, decimal? chargeKept, DateTime nowUtc)
    {
        CheckId(orderId, nameof(orderId));
        return Create(studentId, NotificationKind.NoShowRecorded, nowUtc, new Details { OrderId = orderId, MenuDate = menuDate, Amount = chargeKept });
    }

    /// <summary>Marks it read, once: a second mark keeps the first time.</summary>
    public void MarkRead(DateTime nowUtc)
    {
        CheckUtc(nowUtc);
        ReadAtUtc ??= nowUtc;
    }

    /// <summary>The student does not want this kind by email, or can no longer get one (D70, R40): none is sent.</summary>
    public void EmailNotWanted()
    {
        CheckPending();
        EmailState = NotificationEmailState.NotWanted;
    }

    public void EmailSent()
    {
        CheckPending();
        EmailState = NotificationEmailState.Sent;
    }

    /// <summary>One more failed send; at <paramref name="maxAttempts"/> the email is given up (<c>Failed</c>), the notification stays.</summary>
    public void EmailFailed(int maxAttempts)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxAttempts);
        CheckPending();
        EmailAttempts++;
        if (EmailAttempts >= maxAttempts)
        {
            EmailState = NotificationEmailState.Failed;
        }
    }

    /// <summary>Only a pending email changes: the background service reads only those, so anything else is a bug.</summary>
    private void CheckPending()
    {
        if (EmailState != NotificationEmailState.Pending)
        {
            throw new InvalidOperationException($"The email is already {EmailState}.");
        }
    }

    private static Notification MoneyMoved(Guid studentId, NotificationKind kind, decimal amount, DateTime nowUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        return Create(studentId, kind, nowUtc, new Details { Amount = amount });
    }

    private static Notification Create(Guid studentId, NotificationKind kind, DateTime nowUtc, Details details)
    {
        CheckId(studentId, nameof(studentId));
        CheckUtc(nowUtc);
        return new Notification(Guid.CreateVersion7(), studentId, kind, nowUtc)
        {
            MenuDate = details.MenuDate,
            MenuItemId = details.MenuItemId,
            DishName = details.DishName,
            OrderId = details.OrderId,
            Amount = details.Amount,
        };
    }

    private static void CheckId(Guid id, string name)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("An id is required.", name);
        }
    }

    /// <summary>A local instant would be stored as if it were UTC: a bug in the caller (as <c>Cart</c>).</summary>
    private static void CheckUtc(DateTime instant)
    {
        if (instant.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException($"Must be a UTC instant (Kind is {instant.Kind}).", nameof(instant));
        }
    }

    /// <summary>The values a kind's text needs; the others stay <c>null</c>.</summary>
    private sealed record Details
    {
        public DateOnly? MenuDate { get; init; }

        public Guid? MenuItemId { get; init; }

        public string? DishName { get; init; }

        public Guid? OrderId { get; init; }

        public decimal? Amount { get; init; }
    }
}
