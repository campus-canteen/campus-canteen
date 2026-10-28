using CampusCanteen.Api.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Fakes;

public static class TestClockExtensions
{
    /// <summary>The real <see cref="CanteenClock"/> on top of the clock, with the default canteen options (10:00 cutoff).</summary>
    public static CanteenClock ToCanteenClock(this TestClock clock) => new(clock, Options.Create(new CanteenOptions()));
}
