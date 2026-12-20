using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Domain.Audit;

/// <summary>
/// The audit log's read side for the administrator (R45): plain rows, newest first (by instant, then id), the actor's
/// name and email and an account target's email read from the accounts now (<c>null</c> once the account is deleted,
/// R37). <c>fromUtc</c> is included, <c>toUtc</c> left out. Never fails: an empty period is an empty list.
/// </summary>
public interface IAuditLogReader
{
    /// <summary>One page: <paramref name="skip"/> and <paramref name="take"/> cut it; the total counts the period.</summary>
    Task<AuditLogPage> GetPageAsync(DateTime fromUtc, DateTime toUtc, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>Every entry of the period, for the export.</summary>
    Task<IReadOnlyList<AuditRow>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
}

public sealed record AuditLogPage(IReadOnlyList<AuditRow> Entries, int TotalCount);

public sealed record AuditRow(
    Guid Id,
    DateTime AtUtc,
    AuditActor Actor,
    AuditAction Action,
    AuditTarget Target,
    AuditValues Values);

/// <summary>The staff member who acted; name and email <c>null</c> only if the account is gone.</summary>
public sealed record AuditActor(Guid Id, string? Name, string? Email);

/// <summary>What was acted on: its id, the copied label, and an account's email read now.</summary>
public sealed record AuditTarget(Guid? Id, string? Label, string? Email);

public sealed record AuditValues(decimal? Amount, decimal? PreviousAmount, AccountRole? Role, bool? IsActive);
