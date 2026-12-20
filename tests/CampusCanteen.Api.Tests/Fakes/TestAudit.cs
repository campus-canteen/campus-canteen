using CampusCanteen.Api.Features.Audit.Shared;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>An <see cref="AuditTrail"/> over a fake log (R45), for the handlers that record staff actions.</summary>
public static class TestAudit
{
    /// <summary>The staff account acting in a handler test.</summary>
    public static readonly Guid Actor = new("01a10000-0000-7000-8000-00000000a11d");

    /// <summary>A trail whose entries nobody reads.</summary>
    public static AuditTrail Trail() => Trail(new FakeAuditLogRepository());

    /// <summary>The test's log, on <see cref="TestClock.MondayMorning"/>.</summary>
    public static AuditTrail Trail(FakeAuditLogRepository log) => Trail(log, TestClock.MondayMorning());

    public static AuditTrail Trail(FakeAuditLogRepository log, TestClock clock) => new(log, clock.ToCanteenClock());
}
