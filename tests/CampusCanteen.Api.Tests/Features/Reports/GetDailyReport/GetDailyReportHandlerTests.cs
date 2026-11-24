using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Features.Reports.GetDailyReport;

public sealed class GetDailyReportHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    [Fact]
    public async Task Given_TwoDishes_When_Reporting_Then_SumsTheDayAndCountsOrderedAsCollectPickedUpAndNoShow()
    {
        var soup = new DailyReportDish(Guid.CreateVersion7(), "Soup", 10, 0, 3, 2, 1, 4);
        var pasta = new DailyReportDish(Guid.CreateVersion7(), "Pasta", 5, 5, 0, 0, 0, 0);
        var slot = new DailyReportSlot(new TimeOnly(12, 0), new TimeOnly(12, 15), 20, 4);
        var report = new DailyReport(Guid.CreateVersion7(), Monday, [pasta, soup], [slot]);
        var handler = new GetDailyReportHandler(new FakeDailyReportReader(report));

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
        });
        result.Value.Dishes.Should().Equal(
            new GetDailyReportDishResponse(pasta.MenuItemId, "Pasta", 5, 5, 0, 0, 0, 0, 0),
            new GetDailyReportDishResponse(soup.MenuItemId, "Soup", 10, 0, 6, 3, 2, 1, 4));
        result.Value.Slots.Should().Equal(new GetDailyReportSlotResponse(new TimeOnly(12, 0), new TimeOnly(12, 15), 20, 4));
    }

    [Fact]
    public async Task Given_NoMenuThatDay_When_Reporting_Then_ReturnsDailyMenuNotFound()
    {
        var handler = new GetDailyReportHandler(new FakeDailyReportReader());

        var result = await handler.HandleAsync(new GetDailyReportQuery(Monday), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
    }

    [Fact]
    public async Task Given_NoDate_When_Reporting_Then_ReturnsDateRequired()
    {
        var handler = new GetDailyReportHandler(new FakeDailyReportReader());

        var result = await handler.HandleAsync(new GetDailyReportQuery(null), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.DateRequired");
    }
}
