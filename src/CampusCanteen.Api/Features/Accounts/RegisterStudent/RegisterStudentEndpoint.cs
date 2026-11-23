using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.RegisterStudent;

/// <summary><c>POST /api/v1/accounts/register</c>: a student makes an account (D42, README §7). It does not sign in.</summary>
public static class RegisterStudentEndpoint
{
    public const string Name = "RegisterStudent";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/register", HandleAsync).WithName(Name).AllowAnonymous();

    private static async Task<Results<Created<AccountResponse>, ProblemHttpResult>> HandleAsync(
        RegisterStudentRequest request,
        ICommandHandler<RegisterStudentCommand, AccountResponse> handler,
        CancellationToken cancellationToken)
    {
        // No Location header: an account is read back through GET /api/v1/auth/me once signed in.
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.Created((string?)null, result.Value) : result.Error.ToProblem();
    }
}
