using System.Globalization;

using CampusCanteen.Api.Features.Reports.GetPeriodReport;
using CampusCanteen.Api.Features.Reports.Shared;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Features.Reports.GetPeriodReport;

public sealed class GetPeriodReportHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private static readonly TakingsResponse NoMoney = new(0m, 0m, 0m, 0m);

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_TwoDaysAndTwoDishes_When_Reporting_Then_SumsTotalsRoundsRatesGivesTheWasteAndLeavesAnUnratedDishWithoutShare()
    {
        var soup = new PeriodReportDish(Guid.CreateVersion7(), "Soup", "Soup", 2, 20, 9, 5, 2, 3, 2, 3, 9m);
        var pasta = new PeriodReportDish(Guid.CreateVersion7(), "Pasta", "Main", 1, 10, 4, 2, 1, 0, 0, 0, 4.50m);
        var day1 = new PeriodReportDay(Monday, 15, 7, 4, 2, 3, 9m);
        var day2 = new PeriodReportDay(Monday.AddDays(1), 15, 6, 3, 1, 0, 4.50m);
        var reader = new FakePeriodReportReader(new PeriodReport([day1, day2], [pasta, soup]));
        var handler = new GetPeriodReportHandler(reader, new FakeTakingsReader());

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday, Monday.AddDays(6)), CancellationToken.None);

        reader.LastRange.Should().Be((Monday, Monday.AddDays(6)));
        result.IsSuccess.Should().BeTrue();
        result.Value.From.Should().Be(Monday);
        result.Value.To.Should().Be(Monday.AddDays(6));
        result.Value.Totals.Should().Be(new GetPeriodReportTotalsResponse(2, 30, 13, 7, 3, 3, 0.3, 17, 20, 0.6667, 13.50m, NoMoney));
        result.Value.Days.Should().Equal(
            new GetPeriodReportDayResponse(Monday, 15, 7, 4, 2, 3, 8, 10, 9m, NoMoney),
            new GetPeriodReportDayResponse(Monday.AddDays(1), 15, 6, 3, 1, 0, 9, 10, 4.50m, NoMoney));
        result.Value.Dishes.Should().Equal(
            new GetPeriodReportDishResponse(pasta.MenuItemId, "Pasta", "Main", 1, 10, 4, 2, 1, 0, 0, 0, null, 6, 7, 4.50m),
            new GetPeriodReportDishResponse(soup.MenuItemId, "Soup", "Soup", 2, 20, 9, 5, 2, 3, 2, 3, 0.6667, 11, 13, 9m));
    }

    [Fact]
    [Trait("Rule", "R33")]
    public async Task Given_TakingsOnSomeDays_When_Reporting_Then_GivesEachDayItsMoneyZerosTheRestAndSumsThem()
    {
        var days = new[]
        {
            new PeriodReportDay(Monday, 10, 4, 2, 1, 0, 0m),
            new PeriodReportDay(Monday.AddDays(1), 10, 4, 2, 1, 0, 0m),
            new PeriodReportDay(Monday.AddDays(2), 10, 4, 2, 1, 0, 0m),
        };
        var takings = new FakeTakingsReader(
            new DayTakings(Monday, 20.50m, 10m, 5m, 6m),
            new DayTakings(Monday.AddDays(2), 9.50m, 3.25m, 0m, 0m));
        var handler = new GetPeriodReportHandler(new FakePeriodReportReader(new PeriodReport(days, [])), takings);

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday, Monday.AddDays(6)), CancellationToken.None);

        takings.LastRange.Should().Be((Monday, Monday.AddDays(6)));
        result.Value.Days.Select(day => day.Takings).Should().Equal(
            new TakingsResponse(20.50m, 10m, 5m, 6m),
            NoMoney,
            new TakingsResponse(9.50m, 3.25m, 0m, 0m));
        result.Value.Totals.Takings.Should().Be(new TakingsResponse(30m, 13.25m, 5m, 6m));
    }

    [Fact]
    public async Task Given_NothingPickedUpOrMissed_When_Reporting_Then_NoShowRateIsZero()
    {
        var day = new PeriodReportDay(Monday, 10, 4, 0, 0, 2, 0m);
        var handler = new GetPeriodReportHandler(new FakePeriodReportReader(new PeriodReport([day], [])), new FakeTakingsReader());

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday, Monday), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Totals.NoShowRate.Should().Be(0d);
    }

    [Fact]
    public async Task Given_NoMenuInThePeriod_When_Reporting_Then_TheWasteIsZero()
    {
        var handler = new GetPeriodReportHandler(new FakePeriodReportReader(), new FakeTakingsReader());

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday, Monday), CancellationToken.None);

        result.Value.Totals.Should().BeEquivalentTo(new { Leftover = 0, Wasted = 0, WasteRate = 0d, NoShowValue = 0m });
    }

    [Fact]
    public async Task Given_Exactly92Days_When_Reporting_Then_Succeeds()
    {
        var to = Monday.AddDays(91);
        var reader = new FakePeriodReportReader();
        var handler = new GetPeriodReportHandler(reader, new FakeTakingsReader());

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday, to), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        reader.LastRange.Should().Be((Monday, to));
    }

    [Theory]
    [InlineData(null, "2026-11-02")]
    [InlineData("2026-11-02", null)]
    [InlineData(null, null)]
    public async Task Given_MissingDate_When_Reporting_Then_ReturnsPeriodRequired(string? fromText, string? toText)
    {
        DateOnly? from = fromText is null ? null : DateOnly.Parse(fromText, CultureInfo.InvariantCulture);
        DateOnly? to = toText is null ? null : DateOnly.Parse(toText, CultureInfo.InvariantCulture);
        var handler = new GetPeriodReportHandler(new FakePeriodReportReader(), new FakeTakingsReader());

        var result = await handler.HandleAsync(new GetPeriodReportQuery(from, to), CancellationToken.None);

        result.Error.Code.Should().Be("Report.PeriodRequired");
    }

    [Fact]
    public async Task Given_FromAfterTo_When_Reporting_Then_ReturnsInvalidPeriod()
    {
        var handler = new GetPeriodReportHandler(new FakePeriodReportReader(), new FakeTakingsReader());

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday.AddDays(1), Monday), CancellationToken.None);

        result.Error.Code.Should().Be("Report.InvalidPeriod");
    }

    [Fact]
    public async Task Given_MoreThan92Days_When_Reporting_Then_ReturnsPeriodTooLong()
    {
        var handler = new GetPeriodReportHandler(new FakePeriodReportReader(), new FakeTakingsReader());

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday, Monday.AddDays(92)), CancellationToken.None);

        result.Error.Code.Should().Be("Report.PeriodTooLong");
    }
}
