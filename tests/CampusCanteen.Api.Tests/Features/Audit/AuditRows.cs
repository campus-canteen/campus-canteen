using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Tests.Features.Audit;

/// <summary>Rows as <see cref="IAuditLogReader"/> returns them, for the audit queries' tests.</summary>
internal static class AuditRows
{
    public static readonly AuditActor Manager = new(Guid.CreateVersion7(), "Maria Manager", "manager@canteen.example");

    public static AuditRow Row(DateTime atUtc, AuditAction action = AuditAction.DishCreated, AuditTarget? target = null, AuditValues? values = null) =>
        new(Guid.CreateVersion7(), atUtc, Manager, action, target ?? new AuditTarget(Guid.CreateVersion7(), "Tomato soup", null),
            values ?? new AuditValues(12.5m, null, null, null));

    public static AuditRow StaffChange(DateTime atUtc) =>
        Row(atUtc, AuditAction.StaffChanged, new AuditTarget(Guid.CreateVersion7(), null, "cook@canteen.example"),
            new AuditValues(null, null, AccountRole.CounterStaff, false));

    public static DateTime Utc(int day, int hour, int minute = 0) => new(2026, 11, day, hour, minute, 0, DateTimeKind.Utc);
}
