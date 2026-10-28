using System.Text.Json;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

public static class ProblemDetailsExtensions
{
    /// <summary>Reads the <c>code</c> extension of a ProblemDetails body (README §7).</summary>
    public static async Task<string?> ReadProblemCodeAsync(this HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);

        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return body.RootElement.GetProperty("code").GetString();
    }
}
