namespace CampusCanteen.Domain.Notifications;

/// <summary>The notification kinds in a fixed order, and their names on the wire (D70), as <c>AllergenList</c> for allergens.</summary>
public static class NotificationKindList
{
    public static IReadOnlyList<NotificationKind> Ordered { get; } =
    [
        NotificationKind.DishBack, NotificationKind.CutoffReminder, NotificationKind.TopUpCredited, NotificationKind.CounterTopUp,
        NotificationKind.CounterPayOut, NotificationKind.NoShowRecorded,
    ];

    public static NotificationKind All { get; } = Ordered.Aggregate(NotificationKind.None, (all, kind) => all | kind);

    /// <summary>Whether every flag set is one of the kinds.</summary>
    public static bool IsFromList(NotificationKind kinds) => (kinds & ~All) == NotificationKind.None;

    /// <summary>The kinds named, any case; an unknown name is <c>Notification.UnknownKind</c> (400). None named is none.</summary>
    public static Result<NotificationKind> Parse(IEnumerable<string?>? names)
    {
        var kinds = NotificationKind.None;
        foreach (var name in names ?? [])
        {
            var match = Ordered.FirstOrDefault(kind => string.Equals(kind.ToString(), name?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match == NotificationKind.None)
            {
                return NotificationErrors.UnknownKind(name);
            }

            kinds |= match;
        }

        return kinds;
    }

    /// <summary>The names of the kinds set, in the list's order.</summary>
    public static IReadOnlyList<string> Names(NotificationKind kinds) =>
        Ordered.Where(kind => kinds.HasFlag(kind)).Select(kind => kind.ToString()).ToArray();
}
