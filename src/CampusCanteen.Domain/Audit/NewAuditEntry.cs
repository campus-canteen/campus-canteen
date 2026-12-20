using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Domain.Audit;

/// <summary>
/// What an audit entry records (R45): who acted, what they did and to what. <see cref="TargetLabel"/> is a copy for what
/// may be deleted (a dish's name, a menu's date); an account is named by <see cref="TargetId"/> only, read live, so a
/// deleted student's entries lose the email (R37). The values are the action's own: a price and the one before, a
/// top-up's or payout's amount, a staff account's new role and state.
/// </summary>
public sealed record NewAuditEntry(Guid ActorId, AuditAction Action, Guid? TargetId)
{
    public string? TargetLabel { get; init; }

    public decimal? Amount { get; init; }

    public decimal? PreviousAmount { get; init; }

    public AccountRole? Role { get; init; }

    public bool? IsActive { get; init; }
}
