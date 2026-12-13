using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Wallets.GetMyWallet;

/// <summary><c>GET /api/v1/me/wallet?page=</c>: the signed-in student's balance and history (README §7, D66).</summary>
public static class GetMyWalletEndpoint
{
    public const string Name = "GetMyWallet";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapGet("/wallet", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<Ok<GetMyWalletResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetMyWalletRequest request,
        ClaimsPrincipal user,
        IQueryHandler<GetMyWalletQuery, GetMyWalletResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
