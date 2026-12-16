using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.ChangePassword;

/// <summary>
/// <c>PUT /api/v1/me/password</c>: the signed-in account changes its own password (R26, D58); every role. After the
/// handler succeeds, this session gets a cookie with the new security stamp, so it stays signed in while every other
/// session of the account ends.
/// </summary>
public static class ChangePasswordEndpoint
{
    public const string Name = "ChangePassword";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/password", HandleAsync).WithName(Name);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        ChangePasswordRequest request,
        ICommandHandler<ChangePasswordCommand, SignedInAccount> handler,
        ClaimsPrincipal user,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        if (result.IsFailure)
        {
            // R30's lock also gives the Retry-After header.
            return result.Error.ToProblem(httpContext.Response);
        }

        // The one thing the handler cannot do: replace this session's cookie (ADR-042, ADR-058).
        var account = result.Value.Account;
        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            AccountClaims.ToPrincipal(account.Id, Enum.Parse<AccountRole>(account.Role), result.Value.SecurityStamp));
        return TypedResults.NoContent();
    }
}
