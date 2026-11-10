using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Canteen.GetCanteenSettings;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Canteen.GetCanteenSettings;

public sealed class GetCanteenSettingsHandlerTests
{
    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_MondayBefore10Local_When_GettingSettings_Then_ReturnsTheCanteenClockWithTodayOpen()
    {
        var handler = new GetCanteenSettingsHandler(TestClock.MondayMorning().ToCanteenClock());

        var result = await handler.HandleAsync(new GetCanteenSettingsQuery(), CancellationToken.None);

        result.Value.Should().Be(new GetCanteenSettingsResponse("Europe/Bucharest", new TimeOnly(10, 0), new DateOnly(2026, 11, 2), false));
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_ClockAt10Local_When_GettingSettings_Then_TodayOrdersAreClosed()
    {
        var handler = new GetCanteenSettingsHandler(TestClock.AtLocal(2026, 11, 2, 10, 0).ToCanteenClock());

        var result = await handler.HandleAsync(new GetCanteenSettingsQuery(), CancellationToken.None);

        result.Value.TodayOrdersClosed.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_CutoffConfiguredLater_When_GettingSettingsAfter10_Then_ReturnsTheConfiguredCutoffWithTodayOpen()
    {
        var options = Options.Create(new CanteenOptions { OrderCutoffLocal = new TimeOnly(23, 59) });
        var handler = new GetCanteenSettingsHandler(new CanteenClock(TestClock.AtLocal(2026, 11, 2, 17, 0), options));

        var result = await handler.HandleAsync(new GetCanteenSettingsQuery(), CancellationToken.None);

        result.Value.OrderCutoffLocal.Should().Be(new TimeOnly(23, 59));
        result.Value.TodayOrdersClosed.Should().BeFalse();
    }
}
