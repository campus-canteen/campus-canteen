using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Wallets.StartCardTopUp;

/// <summary><c>POST /api/v1/me/wallet/card-top-ups</c>: the signed-in student gets a checkout to pay in the wallet page (README §7, D67, D81).</summary>
public static class StartCardTopUpEndpoint
{
    public const string Name = "StartCardTopUp";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapPost("/wallet/card-top-ups", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<Ok<StartCardTopUpResponse>, ProblemHttpResult>> HandleAsync(
        StartCardTopUpRequest request,
        ClaimsPrincipal user,
        ICommandHandler<StartCardTopUpCommand, StartCardTopUpResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
