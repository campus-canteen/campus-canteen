using CampusCanteen.Api.Common;

using Microsoft.AspNetCore.Http;

namespace CampusCanteen.Api.Tests.Common;

/// <summary>
/// The code of a body over a route's limit (README §7). Kestrel enforces the limit and the integration tests' server does
/// not, so the mapping is tested on its own; the other HTTP-layer codes are tested over HTTP.
/// </summary>
public sealed class RequestErrorsTests
{
    [Fact]
    public void Given_ABodyOverTheLimit_When_TheProblemIsWritten_Then_ItsCodeIsRequestTooLarge()
    {
        var context = new ProblemDetailsContext { HttpContext = new DefaultHttpContext() };
        context.ProblemDetails.Status = StatusCodes.Status413PayloadTooLarge;

        RequestErrors.AddHttpLayerCode(context);

        context.ProblemDetails.Extensions["code"].Should().Be("Request.TooLarge");
    }
}
