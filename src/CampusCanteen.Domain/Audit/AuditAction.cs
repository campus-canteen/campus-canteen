namespace CampusCanteen.Domain.Audit;

/// <summary>
/// What a staff member did (R45, D78). Stored as a number: the values are never renumbered, a new action takes the next.
/// </summary>
public enum AuditAction
{
    DishCreated = 0,
    DishChanged = 1,
    DishDeactivated = 2,
    DishReactivated = 3,
    DishDeleted = 4,
    MenuPublished = 5,
    MenuChanged = 6,
    MenuDeleted = 7,
    StaffCreated = 8,
    StaffChanged = 9,
    StaffPasswordReset = 10,
    StudentDeactivated = 11,
    StudentReactivated = 12,
    WalletToppedUp = 13,
    WalletPaidOut = 14,
}
