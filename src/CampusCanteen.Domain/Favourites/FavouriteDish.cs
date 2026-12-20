namespace CampusCanteen.Domain.Favourites;

/// <summary>
/// A dish the student starred (R43, Sprint 9 item 1), kept on the account. A star holds nothing and promises nothing:
/// the menu only shows it. Whether the dish exists needs the dishes, so the handler's; the shape is checked here.
/// </summary>
public sealed class FavouriteDish
{
    // Star and EF Core both use it.
    private FavouriteDish(Guid id, Guid studentId, Guid menuItemId, DateTime createdAtUtc)
    {
        Id = id;
        StudentId = studentId;
        MenuItemId = menuItemId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; }

    public Guid StudentId { get; }

    public Guid MenuItemId { get; }

    public DateTime CreatedAtUtc { get; }

    /// <summary>The request's own checks: a student and a dish (400 whatever is stored).</summary>
    public static Result CanStar(Guid studentId, Guid menuItemId)
    {
        if (studentId == Guid.Empty)
        {
            return FavouriteErrors.StudentRequired;
        }

        return menuItemId == Guid.Empty ? FavouriteErrors.MenuItemRequired : Result.Success();
    }

    public static Result<FavouriteDish> Star(Guid studentId, Guid menuItemId, DateTime nowUtc)
    {
        var valid = CanStar(studentId, menuItemId);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            // A local instant would be stored as if it were UTC: a bug in the caller (as WaitlistEntry).
            throw new ArgumentException($"Must be a UTC instant (Kind is {nowUtc.Kind}).", nameof(nowUtc));
        }

        return new FavouriteDish(Guid.CreateVersion7(), studentId, menuItemId, nowUtc);
    }
}
