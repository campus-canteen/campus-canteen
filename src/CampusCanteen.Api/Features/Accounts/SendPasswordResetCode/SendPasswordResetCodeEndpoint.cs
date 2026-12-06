using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;

/// <summary>
/// <c>POST /api/v1/accounts/password/reset/code</c>: a student who forgot the password asks for a code by email (R25,
/// D58). Open: the student cannot sign in. 202 with no body whatever the email, so the route never says whether an
/// account exists; only a malformed email is refused (400).
/// </summary>
public static class SendPasswordResetCodeEndpoint
{
    public const string Name = "SendPasswordResetCode";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/password/reset/code", HandleAsync).WithName(Name).AllowAnonymous();

    private static async Task<Results<Accepted, ProblemHttpResult>> HandleAsync(
        SendPasswordResetCodeRequest request,
        ICommandHandler<SendPasswordResetCodeCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.Accepted((string?)null) : result.Error.ToProblem();
    }
}
