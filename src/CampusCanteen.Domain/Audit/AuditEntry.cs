using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Domain.Audit;

/// <summary>
/// One staff action, recorded in the same save as the action (R45, D78): a dish, a menu, a staff or student account,
/// a wallet's top-up or payout. Entries are only added, never changed or removed. Every value is the action's own
/// (see <see cref="NewAuditEntry"/>); the UI words each action in its language.
/// </summary>
public sealed class AuditEntry
{
    /// <summary>The longest copied label kept (a dish's name is at most 100 characters; a date is 10).</summary>
    public const int TargetLabelMaxLength = 200;

    // For EF Core materialisation only, and Record.
    private AuditEntry(Guid id, DateTime atUtc, Guid actorId, AuditAction action, Guid? targetId)
    {
        Id = id;
        AtUtc = atUtc;
        ActorId = actorId;
        Action = action;
        TargetId = targetId;
    }

    public Guid Id { get; }

    public DateTime AtUtc { get; }

    /// <summary>The staff account that acted.</summary>
    public Guid ActorId { get; }

    public AuditAction Action { get; }

    /// <summary>The dish, menu or account acted on; <c>null</c> never for today's actions, kept nullable for later ones.</summary>
    public Guid? TargetId { get; }

    public string? TargetLabel { get; private init; }

    public decimal? Amount { get; private init; }

    public decimal? PreviousAmount { get; private init; }

    public AccountRole? Role { get; private init; }

    public bool? IsActive { get; private init; }

    /// <summary>
    /// Records an action. Its inputs come from the handler that did it, never from a request, so a bad one is a bug in
    /// that handler and throws: no actor, an action not on the list, a local instant.
    /// </summary>
    public static AuditEntry Record(NewAuditEntry entry, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.ActorId == Guid.Empty)
        {
            throw new ArgumentException("An audit entry needs the staff account that acted.", nameof(entry));
        }

        if (!Enum.IsDefined(entry.Action))
        {
            throw new ArgumentException($"Unknown audit action {(int)entry.Action}.", nameof(entry));
        }

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException($"Must be a UTC instant (Kind is {nowUtc.Kind}).", nameof(nowUtc));
        }

        return new AuditEntry(Guid.CreateVersion7(), nowUtc, entry.ActorId, entry.Action, entry.TargetId)
        {
            TargetLabel = Label(entry.TargetLabel),
            Amount = entry.Amount,
            PreviousAmount = entry.PreviousAmount,
            Role = entry.Role,
            IsActive = entry.IsActive,
        };
    }

    private static string? Label(string? label)
    {
        var trimmed = label?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= TargetLabelMaxLength ? trimmed : trimmed[..TargetLabelMaxLength];
    }
}
