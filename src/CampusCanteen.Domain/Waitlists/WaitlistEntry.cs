namespace CampusCanteen.Domain.Waitlists;

/// <summary>
/// A student waiting for a sold-out dish of one day (D70). It only asks to be told: nothing is held or reserved, and
/// the first student to order a portion that comes back gets it (R4 unchanged). Whether the dish is sold out and the
/// day still open needs the menu and the clock, so the handler's; the shape is checked here.
/// </summary>
public sealed class WaitlistEntry
{
    // Join and EF Core both use it.
    private WaitlistEntry(Guid id, Guid studentId, DateOnly menuDate, Guid menuItemId, DateTime createdAtUtc)
    {
        Id = id;
        StudentId = studentId;
        MenuDate = menuDate;
        MenuItemId = menuItemId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; }

    public Guid StudentId { get; }

    public DateOnly MenuDate { get; }

    public Guid MenuItemId { get; }

    public DateTime CreatedAtUtc { get; }

    /// <summary>The request's own checks: a student, a menu date and a dish (400 whatever is stored).</summary>
    public static Result CanJoin(Guid studentId, DateOnly menuDate, Guid menuItemId)
    {
        if (studentId == Guid.Empty)
        {
            return WaitlistErrors.StudentRequired;
        }

        if (menuDate == default)
        {
            return WaitlistErrors.MenuDateRequired;
        }

        return menuItemId == Guid.Empty ? WaitlistErrors.MenuItemRequired : Result.Success();
    }

    public static Result<WaitlistEntry> Join(Guid studentId, DateOnly menuDate, Guid menuItemId, DateTime nowUtc)
    {
        var valid = CanJoin(studentId, menuDate, menuItemId);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            // A local instant would be stored as if it were UTC: a bug in the caller (as Cart).
            throw new ArgumentException($"Must be a UTC instant (Kind is {nowUtc.Kind}).", nameof(nowUtc));
        }

        return new WaitlistEntry(Guid.CreateVersion7(), studentId, menuDate, menuItemId, nowUtc);
    }
}
