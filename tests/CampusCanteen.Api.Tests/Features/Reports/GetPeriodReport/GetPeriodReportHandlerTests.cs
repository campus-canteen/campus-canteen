using System.Globalization;

using CampusCanteen.Api.Features.Reports.GetPeriodReport;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Features.Reports.GetPeriodReport;

public sealed class GetPeriodReportHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_TwoDaysAndTwoDishes_When_Reporting_Then_SumsTotalsRoundsRatesAndLeavesAnUnratedDishWithoutShare()
    {
        var soup = new PeriodReportDish(Guid.CreateVersion7(), "Soup", "Soup", 2, 20, 9, 5, 2, 3, 2, 3);
        var pasta = new PeriodReportDish(Guid.CreateVersion7(), "Pasta", "Main", 1, 10, 4, 2, 1, 0, 0, 0);
        var day1 = new PeriodReportDay(Monday, 15, 7, 4, 2, 3);
        var day2 = new PeriodReportDay(Monday.AddDays(1), 15, 6, 3, 1, 0);
        var reader = new FakePeriodReportReader(new PeriodReport([day1, day2], [pasta, soup]));
        var handler = new GetPeriodReportHandler(reader);

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday, Monday.AddDays(6)), CancellationToken.None);

        reader.LastRange.Should().Be((Monday, Monday.AddDays(6)));
        result.IsSuccess.Should().BeTrue();
        result.Value.From.Should().Be(Monday);
        result.Value.To.Should().Be(Monday.AddDays(6));
        result.Value.Totals.Should().Be(new GetPeriodReportTotalsResponse(2, 30, 13, 7, 3, 3, 0.3));
        result.Value.Days.Should().Equal(
            new GetPeriodReportDayResponse(Monday, 15, 7, 4, 2, 3),
            new GetPeriodReportDayResponse(Monday.AddDays(1), 15, 6, 3, 1, 0));
        result.Value.Dishes.Should().Equal(
            new GetPeriodReportDishResponse(pasta.MenuItemId, "Pasta", "Main", 1, 10, 4, 2, 1, 0, 0, 0, null),
            new GetPeriodReportDishResponse(soup.MenuItemId, "Soup", "Soup", 2, 20, 9, 5, 2, 3, 2, 3, 0.6667));
    }

    [Fact]
    public async Task Given_NothingPickedUpOrMissed_When_Reporting_Then_NoShowRateIsZero()
    {
        var day = new PeriodReportDay(Monday, 10, 4, 0, 0, 2);
        var handler = new GetPeriodReportHandler(new FakePeriodReportReader(new PeriodReport([day], [])));

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday, Monday), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Totals.NoShowRate.Should().Be(0d);
    }

    [Fact]
    public async Task Given_Exactly92Days_When_Reporting_Then_Succeeds()
    {
        var to = Monday.AddDays(91);
        var reader = new FakePeriodReportReader();
        var handler = new GetPeriodReportHandler(reader);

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
        var handler = new GetPeriodReportHandler(new FakePeriodReportReader());

        var result = await handler.HandleAsync(new GetPeriodReportQuery(from, to), CancellationToken.None);

        result.Error.Code.Should().Be("Report.PeriodRequired");
    }

    [Fact]
    public async Task Given_FromAfterTo_When_Reporting_Then_ReturnsInvalidPeriod()
    {
        var handler = new GetPeriodReportHandler(new FakePeriodReportReader());

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday.AddDays(1), Monday), CancellationToken.None);

        result.Error.Code.Should().Be("Report.InvalidPeriod");
    }

    [Fact]
    public async Task Given_MoreThan92Days_When_Reporting_Then_ReturnsPeriodTooLong()
    {
        var handler = new GetPeriodReportHandler(new FakePeriodReportReader());

        var result = await handler.HandleAsync(new GetPeriodReportQuery(Monday, Monday.AddDays(92)), CancellationToken.None);

        result.Error.Code.Should().Be("Report.PeriodTooLong");
    }
}
