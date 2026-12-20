using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Api.Features.Reports.Shared;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Features.Reports.GetDailyReport;

public sealed class GetDailyReportHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    [Fact]
    public async Task Given_TwoDishes_When_Reporting_Then_SumsTheDayCountsOrderedAsCollectPickedUpAndNoShowAndGivesTheWaste()
    {
        var soup = new DailyReportDish(Guid.CreateVersion7(), "Soup", 10, 0, 3, 2, 1, 4, 12.50m);
        var pasta = new DailyReportDish(Guid.CreateVersion7(), "Pasta", 5, 5, 0, 0, 0, 0, 0m);
        var slot = new DailyReportSlot(new TimeOnly(12, 0), new TimeOnly(12, 15), 20, 4);
        var report = new DailyReport(Guid.CreateVersion7(), Monday, [pasta, soup], [slot]);
        var handler = new GetDailyReportHandler(new FakeDailyReportReader(report), new FakeTakingsReader());

        var result = await handler.HandleAsync(new GetDailyReportQuery(Monday), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new
        {
            report.MenuId,
            Date = Monday,
            PortionsTotal = 15,
            PortionsOrdered = 6,
            ToCollect = 3,
            PickedUp = 2,
            NoShow = 1,
            TurnedAway = 4,
            Leftover = 9,
            Wasted = 10,
            NoShowValue = 12.50m,
        });
        result.Value.Dishes.Should().Equal(
            new GetDailyReportDishResponse(pasta.MenuItemId, "Pasta", 5, 5, 0, 0, 0, 0, 0, 5, 5, 0m),
            new GetDailyReportDishResponse(soup.MenuItemId, "Soup", 10, 0, 6, 3, 2, 1, 4, 4, 5, 12.50m));
        result.Value.Slots.Should().Equal(new GetDailyReportSlotResponse(new TimeOnly(12, 0), new TimeOnly(12, 15), 20, 4));
        result.Value.Takings.Should().Be(new TakingsResponse(0m, 0m, 0m, 0m));
    }

    [Fact]
    [Trait("Rule", "R33")]
    public async Task Given_TheDaysTakings_When_Reporting_Then_ReadsThatDayOnlyAndGivesItsMoney()
    {
        var report = new DailyReport(Guid.CreateVersion7(), Monday, [], []);
        var takings = new FakeTakingsReader(
            new DayTakings(Monday, 42.50m, 18m, 7.25m, 12m),
            new DayTakings(Monday.AddDays(1), 99m, 99m, 99m, 99m));
        var handler = new GetDailyReportHandler(new FakeDailyReportReader(report), takings);

        var result = await handler.HandleAsync(new GetDailyReportQuery(Monday), CancellationToken.None);

        takings.LastRange.Should().Be((Monday, Monday));
        result.Value.Takings.Should().Be(new TakingsResponse(42.50m, 18m, 7.25m, 12m));
    }

    [Fact]
    public async Task Given_NoMenuThatDay_When_Reporting_Then_ReturnsDailyMenuNotFound()
    {
        var handler = new GetDailyReportHandler(new FakeDailyReportReader(), new FakeTakingsReader());

        var result = await handler.HandleAsync(new GetDailyReportQuery(Monday), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
    }

    [Fact]
    public async Task Given_NoDate_When_Reporting_Then_ReturnsDateRequired()
    {
        var handler = new GetDailyReportHandler(new FakeDailyReportReader(), new FakeTakingsReader());

        var result = await handler.HandleAsync(new GetDailyReportQuery(null), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.DateRequired");
    }
}
