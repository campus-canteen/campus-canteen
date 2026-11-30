using CampusCanteen.Api.Features.Forecast.GetForecastLog;
using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Tests.Features.Forecast.GetForecastLog;

public sealed class GetForecastLogHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private static readonly string HeaderLine =
        "Id,AtUtc,Days,HistoryFrom,HistoryTo,HistoryDays,Provider,Model,Mode,FallbackReason,Outcome,TotalMs,ModelMs,Result,"
        + "HostLabel,Os,Architecture,Cpu,Cores,MemoryMb,Runtime\r\n";

    public static TheoryData<DateOnly?, DateOnly?> InvalidRanges() => new()
    {
        { null, Monday },
        { Monday, null },
        { null, null },
        { Monday.AddDays(1), Monday },
        { Monday, Monday.AddDays(ForecastErrors.MaxLogDays) },
    };

    [Theory]
    [MemberData(nameof(InvalidRanges))]
    public async Task Given_AMissingReversedOrTooLongRange_When_Downloading_Then_ReturnsInvalidLogRangeAndReadsNothing(DateOnly? from, DateOnly? to)
    {
        var log = new FakeForecastLogReader();
        var handler = new GetForecastLogHandler(log, TestClock.MondayMorning().ToCanteenClock());

        var result = await handler.HandleAsync(new GetForecastLogQuery(from, to), CancellationToken.None);

        result.Error.Code.Should().Be("Forecast.InvalidLogRange");
        log.LastRange.Should().BeNull();
    }

    [Fact]
    public async Task Given_TheLongestRange_When_Downloading_Then_ItIsAccepted()
    {
        var handler = new GetForecastLogHandler(new FakeForecastLogReader(), TestClock.MondayMorning().ToCanteenClock());

        var result = await handler.HandleAsync(
            new GetForecastLogQuery(Monday, Monday.AddDays(ForecastErrors.MaxLogDays - 1)),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Given_ADayRange_When_Downloading_Then_ItReadsFromTheCanteensMidnightToTheNextOneInUtc()
    {
        var log = new FakeForecastLogReader();
        var handler = new GetForecastLogHandler(log, TestClock.MondayMorning().ToCanteenClock());

        await handler.HandleAsync(new GetForecastLogQuery(Monday, Monday.AddDays(4)), CancellationToken.None);

        // Bucharest is UTC+2 in November: Mon 2 Nov 00:00 there is Sun 1 Nov 22:00 UTC.
        log.LastRange.Should().Be((
            new DateTime(2026, 11, 1, 22, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 6, 22, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public async Task Given_NoRowInTheRange_When_Downloading_Then_TheFileHasOnlyItsHeaderAndANameWithTheDates()
    {
        var handler = new GetForecastLogHandler(new FakeForecastLogReader(), TestClock.MondayMorning().ToCanteenClock());

        var result = await handler.HandleAsync(new GetForecastLogQuery(Monday, Monday.AddDays(4)), CancellationToken.None);

        result.Value.FileName.Should().Be("campuscanteen-forecast-log-2026-11-02-2026-11-06.csv");
        result.Value.Csv.Should().Be(HeaderLine);
    }

    [Fact]
    public async Task Given_RowsInAndAroundTheRange_When_Downloading_Then_OnlyTheRangesRowsAreWrittenOldestFirstWithEveryField()
    {
        var later = Entry(new DateTime(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc)) with
        {
            Id = Guid.Parse("019a0000-0000-7000-8000-000000000002"),
            HistoryFrom = null,
            HistoryTo = null,
            HistoryDays = 0,
            Model = null,
            Mode = null,
            FallbackReason = "Forecast.NotEnoughHistory",
            Outcome = "error",
            ModelMs = 0,
            Result = null,
        };
        var before = Entry(new DateTime(2026, 11, 1, 21, 59, 59, DateTimeKind.Utc));
        var handler = new GetForecastLogHandler(
            new FakeForecastLogReader(later, Entry(new DateTime(2026, 11, 1, 22, 0, 0, DateTimeKind.Utc)), before),
            TestClock.MondayMorning().ToCanteenClock());

        var result = await handler.HandleAsync(new GetForecastLogQuery(Monday, Monday), CancellationToken.None);

        result.Value.Csv.Should().Be(
            HeaderLine
            + "019a0000-0000-7000-8000-000000000001,2026-11-01T22:00:00.000Z,5,2026-10-05,2026-10-30,20,MlNet,ssa,model,,ok,"
            + "12.5,8.25,\"3,2,4,1,5\",ci,Windows 11,X64,\"Intel(R) Core(TM) i7, 8 cores\",8,16384,.NET 11.0.0\r\n"
            + "019a0000-0000-7000-8000-000000000002,2026-11-02T09:00:00.000Z,5,,,0,MlNet,,,Forecast.NotEnoughHistory,error,"
            + "12.5,0,,ci,Windows 11,X64,\"Intel(R) Core(TM) i7, 8 cores\",8,16384,.NET 11.0.0\r\n");
    }

    [Fact]
    public async Task Given_ARow_When_Downloading_Then_TheBytesStartWithTheUtf8ByteOrderMark()
    {
        var handler = new GetForecastLogHandler(new FakeForecastLogReader(), TestClock.MondayMorning().ToCanteenClock());

        var result = await handler.HandleAsync(new GetForecastLogQuery(Monday, Monday), CancellationToken.None);

        result.Value.ToBytes().Take(3).Should().Equal(0xEF, 0xBB, 0xBF);
    }

    private static ForecastLogEntry Entry(DateTime atUtc) => new(
        Guid.Parse("019a0000-0000-7000-8000-000000000001"),
        atUtc,
        Days: 5,
        HistoryFrom: new DateOnly(2026, 10, 5),
        HistoryTo: new DateOnly(2026, 10, 30),
        HistoryDays: 20,
        Provider: "MlNet",
        Model: "ssa",
        Mode: "model",
        FallbackReason: null,
        Outcome: "ok",
        TotalMs: 12.5,
        ModelMs: 8.25,
        Result: "3,2,4,1,5",
        HostLabel: "ci",
        Os: "Windows 11",
        Architecture: "X64",
        Cpu: "Intel(R) Core(TM) i7, 8 cores",
        Cores: 8,
        MemoryMb: 16384,
        Runtime: ".NET 11.0.0");
}
