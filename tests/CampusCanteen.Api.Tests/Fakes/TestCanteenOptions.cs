using CampusCanteen.Api.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>The canteen options a handler injects (R29's share among them), for handlers that read more than the clock.</summary>
public static class TestCanteenOptions
{
    /// <summary>The defaults of <see cref="CanteenOptions"/>: an order holds at most 20 % of each dish (R29).</summary>
    public static IOptions<CanteenOptions> Default { get; } = Options.Create(new CanteenOptions());

    /// <summary>Another share, e.g. 100 for a test of stock (R4) that orders more than 20 % of a dish.</summary>
    public static IOptions<CanteenOptions> WithShare(int maxShareOfDishPercent) =>
        Options.Create(new CanteenOptions { MaxShareOfDishPercent = maxShareOfDishPercent });
}
