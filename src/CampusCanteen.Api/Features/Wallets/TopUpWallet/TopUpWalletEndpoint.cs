using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Wallets.TopUpWallet;

/// <summary><c>POST /api/v1/wallets/top-ups</c>: counter staff credit cash to a student's wallet (README §7, D66).</summary>
public static class TopUpWalletEndpoint
{
    public const string Name = "TopUpWallet";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/top-ups", HandleAsync).WithName(Name).RequireAuthorization(Policies.CounterStaff);

    private static async Task<Results<Created<TopUpWalletResponse>, ProblemHttpResult>> HandleAsync(
        TopUpWalletRequest request,
        ClaimsPrincipal user,
        ICommandHandler<TopUpWalletCommand, TopUpWalletResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Created((string?)null, result.Value) : result.Error.ToProblem();
    }
}
