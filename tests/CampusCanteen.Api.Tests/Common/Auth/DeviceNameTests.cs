using CampusCanteen.Api.Common.Auth;

namespace CampusCanteen.Api.Tests.Common.Auth;

public class DeviceNameTests
{
    [Theory]
    [Trait("Rule", "R44")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36 Edg/140.0.0.0", "Edge · Windows")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36", "Chrome · Windows")]
    [InlineData("Mozilla/5.0 (Linux; Android 15; Pixel 9) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36", "Chrome · Android")]
    [InlineData("Mozilla/5.0 (Linux; Android 15; SM-S921B) AppleWebKit/537.36 (KHTML, like Gecko) SamsungBrowser/28.0 Chrome/130.0.0.0 Mobile Safari/537.36", "Samsung Internet · Android")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 19_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/19.1 Mobile/15E148 Safari/604.1", "Safari · iPhone")]
    [InlineData("Mozilla/5.0 (iPad; CPU OS 19_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) CriOS/140.0 Mobile/15E148 Safari/604.1", "Chrome · iPad")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 19_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) FxiOS/145.0 Mobile/15E148 Safari/605.1.15", "Firefox · iPhone")]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 15_6) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/19.1 Safari/605.1.15", "Safari · macOS")]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64; rv:145.0) Gecko/20100101 Firefox/145.0", "Firefox · Linux")]
    [InlineData("Mozilla/5.0 (X11; CrOS x86_64 16181.0.0) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36", "Chrome · ChromeOS")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36 OPR/125.0.0.0", "Opera · Windows")]
    public void Given_ABrowsersUserAgent_When_Naming_Then_ReturnsItsBrowserAndSystem(string userAgent, string expected)
    {
        DeviceName.From(userAgent).Should().Be(expected);
    }

    [Theory]
    [Trait("Rule", "R44")]
    [InlineData("PostmanRuntime/7.49.0", null)]
    [InlineData("curl/8.16.0", null)]
    [InlineData("Mozilla/5.0 (Windows NT 10.0) SomeOtherBrowser/1.0", "Windows")]
    [InlineData("Firefox/145.0", "Firefox")]
    [InlineData(null, null)]
    [InlineData("  ", null)]
    public void Given_AHeaderItCannotFullyTell_When_Naming_Then_ReturnsWhatItKnowsOrNull(string? userAgent, string? expected)
    {
        DeviceName.From(userAgent).Should().Be(expected);
    }
}
