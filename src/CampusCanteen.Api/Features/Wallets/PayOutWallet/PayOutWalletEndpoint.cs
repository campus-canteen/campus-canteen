using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Wallets.PayOutWallet;

/// <summary><c>POST /api/v1/wallets/payouts</c>: counter staff pay a student's whole balance out in cash (README §7, D66, D68).</summary>
public static class PayOutWalletEndpoint
{
    public const string Name = "PayOutWallet";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/payouts", HandleAsync).WithName(Name).RequireAuthorization(Policies.CounterStaff);

    private static async Task<Results<Ok<PayOutWalletResponse>, ProblemHttpResult>> HandleAsync(
        PayOutWalletRequest request,
        ClaimsPrincipal user,
        ICommandHandler<PayOutWalletCommand, PayOutWalletResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
