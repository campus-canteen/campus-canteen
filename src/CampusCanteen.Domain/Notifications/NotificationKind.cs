namespace CampusCanteen.Domain.Notifications;

/// <summary>
/// What a notification tells a student (D70). One kind per notification; as flags, the kinds a student wants by email
/// (<c>Account.EmailNotifications</c>, none by default).
/// </summary>
[Flags]
public enum NotificationKind
{
    None = 0,

    /// <summary>A dish the student waits for has portions again, before the day's cutoff.</summary>
    DishBack = 1,

    /// <summary>The day's cutoff is near and the student's saved cart is not ordered yet.</summary>
    CutoffReminder = 2,

    /// <summary>A card top-up was credited to the student's wallet (D67).</summary>
    TopUpCredited = 4,

    /// <summary>The counter marked the student's order a no-show (R6).</summary>
    NoShowRecorded = 8,

    /// <summary>The counter added cash to the student's wallet (R34).</summary>
    CounterTopUp = 16,

    /// <summary>The counter paid the student's whole balance out in cash (R34).</summary>
    CounterPayOut = 32,
}
