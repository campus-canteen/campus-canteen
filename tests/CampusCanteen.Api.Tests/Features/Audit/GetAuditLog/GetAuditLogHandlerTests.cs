using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Audit.GetAuditLog;
using CampusCanteen.Domain.Audit;

using Microsoft.Extensions.Options;

using static CampusCanteen.Api.Tests.Features.Audit.AuditRows;

namespace CampusCanteen.Api.Tests.Features.Audit.GetAuditLog;

[Trait("Rule", "R45")]
public sealed class GetAuditLogHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    [Fact]
    public async Task Given_AStaffChange_When_Reading_Then_ReturnsItsActorActionTargetAndValues()
    {
        var row = StaffChange(Utc(2, 8));
        var handler = Handler(new FakeAuditLogReader(row));

        var result = await handler.HandleAsync(new GetAuditLogQuery(Monday, Monday, 1), CancellationToken.None);

        var entry = result.Value.Entries.Should().ContainSingle().Subject;
        entry.Id.Should().Be(row.Id);
        entry.AtUtc.Should().Be(Utc(2, 8));
        entry.Actor.Should().Be(new Api.Features.Audit.Shared.AuditActorResponse(Manager.Id, "Maria Manager", "manager@canteen.example"));
        entry.Action.Should().Be("StaffChanged");
        entry.Target.Email.Should().Be("cook@canteen.example");
        entry.Role.Should().Be("CounterStaff");
        entry.IsActive.Should().BeFalse();
        entry.Amount.Should().BeNull();
    }

    [Fact]
    public async Task Given_ADish_When_Reading_Then_ReturnsItsLabelAndAmountWithNoRole()
    {
        var handler = Handler(new FakeAuditLogReader(Row(Utc(2, 8))));

        var result = await handler.HandleAsync(new GetAuditLogQuery(Monday, Monday, 1), CancellationToken.None);

        var entry = result.Value.Entries.Should().ContainSingle().Subject;
        entry.Target.Label.Should().Be("Tomato soup");
        entry.Amount.Should().Be(12.5m);
        entry.Role.Should().BeNull();
    }

    [Fact]
    public async Task Given_APeriodOfCanteenDays_When_Reading_Then_AsksFromTheFirstMidnightToTheMidnightAfterTheLast()
    {
        var reader = new FakeAuditLogReader();

        var result = await Handler(reader).HandleAsync(new GetAuditLogQuery(Monday, Monday.AddDays(1), 1), CancellationToken.None);

        // Bucharest is UTC+2 in November.
        reader.LastRange.Should().Be((Utc(1, 22), Utc(3, 22)));
        result.Value.From.Should().Be(Monday);
        result.Value.To.Should().Be(Monday.AddDays(1));
    }

    [Fact]
    public async Task Given_ThreeEntriesAndPagesOfTwo_When_ReadingPageTwo_Then_ReturnsTheOldestWithTheTotal()
    {
        var oldest = Row(Utc(2, 7));
        var reader = new FakeAuditLogReader(oldest, Row(Utc(2, 8)), Row(Utc(2, 9)));

        var result = await Handler(reader, pageSize: 2).HandleAsync(new GetAuditLogQuery(Monday, Monday, 2), CancellationToken.None);

        reader.LastPage.Should().Be((2, 2));
        result.Value.Entries.Should().ContainSingle().Which.Id.Should().Be(oldest.Id);
        result.Value.Page.Should().Be(2);
        result.Value.PageSize.Should().Be(2);
        result.Value.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Given_NothingInThePeriod_When_Reading_Then_ReturnsAnEmptyPage()
    {
        var result = await Handler(new FakeAuditLogReader()).HandleAsync(new GetAuditLogQuery(Monday, Monday, 1), CancellationToken.None);

        result.Value.Entries.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Given_APageBelowOne_When_Reading_Then_ReturnsInvalidPageAndReadsNothing(int page)
    {
        var reader = new FakeAuditLogReader();

        var result = await Handler(reader).HandleAsync(new GetAuditLogQuery(Monday, Monday, page), CancellationToken.None);

        result.Error.Code.Should().Be("Audit.InvalidPage");
        reader.LastPage.Should().BeNull();
    }

    public static TheoryData<DateOnly?, DateOnly?> BadPeriods => new()
    {
        { null, Monday },
        { Monday, null },
        { null, null },
        { Monday.AddDays(1), Monday },
        { Monday, Monday.AddDays(366) },
    };

    [Theory]
    [MemberData(nameof(BadPeriods))]
    public async Task Given_ABadPeriod_When_Reading_Then_ReturnsInvalidPeriodAndReadsNothing(DateOnly? from, DateOnly? to)
    {
        var reader = new FakeAuditLogReader();

        var result = await Handler(reader).HandleAsync(new GetAuditLogQuery(from, to, 0), CancellationToken.None);

        result.Error.Code.Should().Be("Audit.InvalidPeriod");
        reader.LastRange.Should().BeNull();
    }

    [Fact]
    public async Task Given_ThreeHundredSixtySixDays_When_Reading_Then_ReadsThem()
    {
        var reader = new FakeAuditLogReader();

        var result = await Handler(reader).HandleAsync(new GetAuditLogQuery(Monday, Monday.AddDays(365), 1), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Given_NoQuery_When_Reading_Then_Throws()
    {
        var read = () => Handler(new FakeAuditLogReader()).HandleAsync(null!, CancellationToken.None);

        await read.Should().ThrowAsync<ArgumentNullException>();
    }

    private static GetAuditLogHandler Handler(FakeAuditLogReader reader, int pageSize = 50) =>
        new(reader, TestClock.MondayMorning().ToCanteenClock(), Options.Create(new CanteenOptions { AuditLogPageSize = pageSize }));
}
