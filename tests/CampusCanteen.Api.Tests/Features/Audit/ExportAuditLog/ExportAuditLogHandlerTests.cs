using System.Text;

using CampusCanteen.Api.Features.Audit.ExportAuditLog;
using CampusCanteen.Domain.Audit;

using static CampusCanteen.Api.Tests.Features.Audit.AuditRows;

namespace CampusCanteen.Api.Tests.Features.Audit.ExportAuditLog;

[Trait("Rule", "R45")]
public sealed class ExportAuditLogHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    [Fact]
    public async Task Given_TwoEntries_When_Exporting_Then_WritesTheHeaderThenOneRowEachNewestFirst()
    {
        var dish = Row(Utc(2, 7, 5), AuditAction.DishChanged, new AuditTarget(Guid.CreateVersion7(), "Tomato soup", null), new AuditValues(13m, 12.5m, null, null));
        var staff = StaffChange(Utc(2, 9));
        var handler = Handler(new FakeAuditLogReader(dish, staff));

        var result = await handler.HandleAsync(new ExportAuditLogQuery(Monday, Monday), CancellationToken.None);

        var lines = result.Value.Csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        lines.Should().Equal(
            "Id,AtUtc,Action,ActorId,ActorName,ActorEmail,TargetId,TargetLabel,TargetEmail,Amount,PreviousAmount,Role,IsActive",
            $"{staff.Id},2026-11-02T09:00:00.000Z,StaffChanged,{Manager.Id},Maria Manager,manager@canteen.example,{staff.Target.Id},,cook@canteen.example,,,CounterStaff,false",
            $"{dish.Id},2026-11-02T07:05:00.000Z,DishChanged,{Manager.Id},Maria Manager,manager@canteen.example,{dish.Target.Id},Tomato soup,,13.00,12.50,,");
    }

    [Fact]
    public async Task Given_AnActiveFlagAndGoneAccounts_When_Exporting_Then_WritesTrueAndEmptyCells()
    {
        var row = new AuditRow(Guid.CreateVersion7(), Utc(2, 8), new AuditActor(Guid.CreateVersion7(), null, null), AuditAction.StaffCreated,
            new AuditTarget(null, null, null), new AuditValues(null, null, null, true));

        var result = await Handler(new FakeAuditLogReader(row)).HandleAsync(new ExportAuditLogQuery(Monday, Monday), CancellationToken.None);

        result.Value.Csv.Split("\r\n")[1].Should().Be($"{row.Id},2026-11-02T08:00:00.000Z,StaffCreated,{row.Actor.Id},,,,,,,,,true");
    }

    [Fact]
    public async Task Given_APeriod_When_Exporting_Then_NamesTheFileByItsDaysAndAsksTheCanteenDays()
    {
        var reader = new FakeAuditLogReader();

        var result = await Handler(reader).HandleAsync(new ExportAuditLogQuery(Monday, Monday.AddDays(4)), CancellationToken.None);

        result.Value.FileName.Should().Be("campuscanteen-audit-log-2026-11-02-2026-11-06.csv");
        reader.LastRange.Should().Be((Utc(1, 22), Utc(6, 22)));
        result.Value.Csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Should().ContainSingle();
    }

    [Fact]
    public async Task Given_AFile_When_ReadAsBytes_Then_StartsWithTheByteOrderMark()
    {
        var result = await Handler(new FakeAuditLogReader()).HandleAsync(new ExportAuditLogQuery(Monday, Monday), CancellationToken.None);

        result.Value.ToBytes().Take(3).Should().Equal(Encoding.UTF8.GetPreamble());
    }

    [Fact]
    public async Task Given_AReversedPeriod_When_Exporting_Then_ReturnsInvalidPeriodAndReadsNothing()
    {
        var reader = new FakeAuditLogReader();

        var result = await Handler(reader).HandleAsync(new ExportAuditLogQuery(Monday.AddDays(1), Monday), CancellationToken.None);

        result.Error.Code.Should().Be("Audit.InvalidPeriod");
        reader.LastRange.Should().BeNull();
    }

    [Fact]
    public async Task Given_NoQuery_When_Exporting_Then_Throws()
    {
        var export = () => Handler(new FakeAuditLogReader()).HandleAsync(null!, CancellationToken.None);

        await export.Should().ThrowAsync<ArgumentNullException>();
    }

    private static ExportAuditLogHandler Handler(FakeAuditLogReader reader) => new(reader, TestClock.MondayMorning().ToCanteenClock());
}
