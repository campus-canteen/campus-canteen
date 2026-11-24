using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Canteen.GetCanteenSettings;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Canteen.GetCanteenSettings;

public sealed class GetCanteenSettingsHandlerTests
{
    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_MondayBefore10Local_When_GettingSettings_Then_ReturnsTheCanteenClockWithTodayOpenAndTheDefaultPickupWindows()
    {
        var handler = CreateHandler(TestClock.MondayMorning(), new CanteenOptions());

        var result = await handler.HandleAsync(new GetCanteenSettingsQuery(), CancellationToken.None);

        result.Value.Should().Be(new GetCanteenSettingsResponse(
            "Europe/Bucharest", new TimeOnly(10, 0), new DateOnly(2026, 11, 2), false, new TimeOnly(9, 30), new TimeOnly(12, 0), new TimeOnly(15, 0), 15, 20));
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_ClockAt10Local_When_GettingSettings_Then_TodayOrdersAreClosed()
    {
        var handler = CreateHandler(TestClock.AtLocal(2026, 11, 2, 10, 0), new CanteenOptions());

        var result = await handler.HandleAsync(new GetCanteenSettingsQuery(), CancellationToken.None);

        result.Value.TodayOrdersClosed.Should().BeTrue();
    }

    [Fact]
    public async Task Given_ClockBetweenSeconds_When_GettingSettings_Then_NowLocalIsTheCanteenTimeToTheWholeSecond()
    {
        var clock = TestClock.AtLocal(2026, 11, 2, 9, 41);
        clock.Advance(TimeSpan.FromMilliseconds(12_750));
        var handler = CreateHandler(clock, new CanteenOptions());

        var result = await handler.HandleAsync(new GetCanteenSettingsQuery(), CancellationToken.None);

        result.Value.NowLocal.Should().Be(new TimeOnly(9, 41, 12));
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_CutoffConfiguredLater_When_GettingSettingsAfter10_Then_ReturnsTheConfiguredCutoffWithTodayOpen()
    {
        var handler = CreateHandler(TestClock.AtLocal(2026, 11, 2, 17, 0), new CanteenOptions { OrderCutoffLocal = new TimeOnly(23, 59) });

        var result = await handler.HandleAsync(new GetCanteenSettingsQuery(), CancellationToken.None);

        result.Value.OrderCutoffLocal.Should().Be(new TimeOnly(23, 59));
        result.Value.TodayOrdersClosed.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R3")]
    public async Task Given_PickupConfigured_When_GettingSettings_Then_ReturnsTheConfiguredHoursWindowAndCapacity()
    {
        var options = new CanteenOptions
        {
            PickupStartLocal = new TimeOnly(11, 30),
            PickupEndLocal = new TimeOnly(14, 0),
            PickupWindowMinutes = 30,
            MaxOrdersPerWindow = 35,
        };
        var handler = CreateHandler(TestClock.MondayMorning(), options);

        var result = await handler.HandleAsync(new GetCanteenSettingsQuery(), CancellationToken.None);

        result.Value.PickupStartLocal.Should().Be(new TimeOnly(11, 30));
        result.Value.PickupEndLocal.Should().Be(new TimeOnly(14, 0));
        result.Value.PickupWindowMinutes.Should().Be(30);
        result.Value.MaxOrdersPerWindow.Should().Be(35);
    }

    private static GetCanteenSettingsHandler CreateHandler(TestClock clock, CanteenOptions canteen)
    {
        var options = Options.Create(canteen);
        return new GetCanteenSettingsHandler(new CanteenClock(clock, options), options);
    }
}
