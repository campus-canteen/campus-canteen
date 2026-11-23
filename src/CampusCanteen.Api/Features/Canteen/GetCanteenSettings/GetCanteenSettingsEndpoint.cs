using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Canteen.GetCanteenSettings;

/// <summary><c>GET /api/v1/canteen/settings</c>: the canteen's cutoff, today and default pickup windows (README §7, D3, D31).</summary>
public static class GetCanteenSettingsEndpoint
{
    public const string Name = "GetCanteenSettings";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/settings", HandleAsync).WithName(Name).AllowAnonymous();

    private static async Task<Results<Ok<GetCanteenSettingsResponse>, ProblemHttpResult>> HandleAsync(
        IQueryHandler<GetCanteenSettingsQuery, GetCanteenSettingsResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetCanteenSettingsQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
