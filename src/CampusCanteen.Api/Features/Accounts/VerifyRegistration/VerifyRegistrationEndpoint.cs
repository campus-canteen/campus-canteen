using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.VerifyRegistration;

/// <summary>
/// <c>POST /api/v1/accounts/register/verify</c>: the code from the email makes the student's account (R24, D53). Open,
/// and it does not sign in, as registering never did.
/// </summary>
public static class VerifyRegistrationEndpoint
{
    public const string Name = "VerifyRegistration";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/register/verify", HandleAsync).WithName(Name).AllowAnonymous();

    private static async Task<Results<Created<AccountResponse>, ProblemHttpResult>> HandleAsync(
        VerifyRegistrationRequest request,
        ICommandHandler<VerifyRegistrationCommand, AccountResponse> handler,
        CancellationToken cancellationToken)
    {
        // No Location header: an account is read back through GET /api/v1/auth/me once signed in.
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.Created((string?)null, result.Value) : result.Error.ToProblem();
    }
}
