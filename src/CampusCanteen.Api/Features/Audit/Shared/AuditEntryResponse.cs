using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Features.Audit.Shared;

/// <summary>
/// One staff action (R45): when, who, what (the action's name, the UI words it), to what, and the action's own values.
/// An email is <c>null</c> once its account is deleted (R37); a dish's or menu's <c>label</c> is the copy taken then.
/// </summary>
public sealed record AuditEntryResponse(
    Guid Id,
    DateTime AtUtc,
    AuditActorResponse Actor,
    string Action,
    AuditTargetResponse Target,
    decimal? Amount,
    decimal? PreviousAmount,
    string? Role,
    bool? IsActive)
{
    public static AuditEntryResponse From(AuditRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return new(
            row.Id,
            row.AtUtc,
            new AuditActorResponse(row.Actor.Id, row.Actor.Name, row.Actor.Email),
            row.Action.ToString(),
            new AuditTargetResponse(row.Target.Id, row.Target.Label, row.Target.Email),
            row.Values.Amount,
            row.Values.PreviousAmount,
            row.Values.Role?.ToString(),
            row.Values.IsActive);
    }
}

/// <summary>The staff account that acted.</summary>
public sealed record AuditActorResponse(Guid Id, string? Name, string? Email);

/// <summary>What was acted on: its id, the copied label of a dish or menu, an account's email read now.</summary>
public sealed record AuditTargetResponse(Guid? Id, string? Label, string? Email);
