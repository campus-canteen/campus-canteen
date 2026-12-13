using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.GetMyData;

/// <summary>
/// <c>GET /api/v1/me/data</c>: the signed-in student's data as a JSON download (<c>Content-Disposition: attachment</c>,
/// D68); students only.
/// </summary>
public static class GetMyDataEndpoint
{
    public const string Name = "GetMyData";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapGet("/data", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> HandleAsync(
        ClaimsPrincipal user,
        IQueryHandler<GetMyDataQuery, GetMyDataResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMyDataQuery(user.AccountId()), cancellationToken);
        return result.IsSuccess
            ? TypedResults.File(result.Value.ToBytes(), GetMyDataResponse.ContentType, result.Value.FileName)
            : result.Error.ToProblem();
    }
}
