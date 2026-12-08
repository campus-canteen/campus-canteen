using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.SignIn;

/// <summary><c>POST /api/v1/auth/sign-in</c>: one route for every role (D42); the answer carries the role.</summary>
public static class SignInEndpoint
{
    public const string Name = "SignIn";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/sign-in", HandleAsync).WithName(Name).AllowAnonymous();

    private static async Task<Results<Ok<AccountResponse>, ProblemHttpResult>> HandleAsync(
        SignInRequest request,
        ICommandHandler<SignInCommand, SignedInAccount> handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(httpContext.Connection.RemoteIpAddress?.ToString()), cancellationToken);
        if (result.IsFailure)
        {
            // R30's lock also gives the Retry-After header.
            return result.Error.ToProblem(httpContext.Response);
        }

        // The one thing the handler cannot do: set the HTTP-only cookie on this response (ADR-042).
        var account = result.Value.Account;
        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            AccountClaims.ToPrincipal(account.Id, Enum.Parse<AccountRole>(account.Role), result.Value.SecurityStamp));
        return TypedResults.Ok(account);
    }
}
