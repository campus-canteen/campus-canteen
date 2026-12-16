using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusCanteen.Api.Features.Accounts.DeleteMyAccount;

/// <summary>
/// <c>DELETE /api/v1/me</c> with the current password in the body: a student deletes their own account (R37, D68);
/// students only (staff are deactivated, D42). After the handler succeeds this session's cookie is removed; any other
/// session ends at its next request, since the session check no longer finds the account (R18).
/// </summary>
public static class DeleteMyAccountEndpoint
{
    public const string Name = "DeleteMyAccount";

    /// <summary>Maps onto the <c>/me</c> group: the signed-in account itself.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapDelete("", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    // A DELETE's body is never inferred (minimal APIs refuse it at startup), so it is named.
    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [FromBody] DeleteMyAccountRequest request,
        ClaimsPrincipal user,
        ICommandHandler<DeleteMyAccountCommand> handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        if (result.IsFailure)
        {
            // R30's lock also gives the Retry-After header.
            return result.Error.ToProblem(httpContext.Response);
        }

        // The one thing the handler cannot do: end this session (ADR-042, as SignOut).
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return TypedResults.NoContent();
    }
}
