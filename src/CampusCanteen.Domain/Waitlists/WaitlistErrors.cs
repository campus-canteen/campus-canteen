namespace CampusCanteen.Domain.Waitlists;

public static class WaitlistErrors
{
    public static Error StudentRequired => Error.Validation("Waitlist.StudentRequired", "A student id is required.");

    public static Error MenuDateRequired => Error.Validation("Waitlist.MenuDateRequired", "A menu date is required.");

    public static Error MenuItemRequired => Error.Validation("Waitlist.MenuItemRequired", "A menu item id is required.");

    public static Error NotSoldOut => Error.Conflict(
        "Waitlist.NotSoldOut", "The dish still has portions: order it instead of waiting for it.");
}
