using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.GetMe;

/// <summary><c>GET /api/v1/auth/me</c>: who is signed in. Without a valid cookie: 401 <c>Auth.SignInRequired</c>.</summary>
public static class GetMeEndpoint
{
    public const string Name = "GetMe";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/me", HandleAsync).WithName(Name).RequireAuthorization();

    private static async Task<Results<Ok<AccountResponse>, ProblemHttpResult>> HandleAsync(
        ClaimsPrincipal user,
        IQueryHandler<GetMeQuery, AccountResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMeQuery(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
