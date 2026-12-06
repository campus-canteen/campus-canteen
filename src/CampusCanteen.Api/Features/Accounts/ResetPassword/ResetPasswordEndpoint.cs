using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.ResetPassword;

/// <summary>
/// <c>POST /api/v1/accounts/password/reset</c>: the code from the email sets a student's new password (R25, D58). Open,
/// since the student cannot sign in, and it does not sign in either: 204, then the student signs in with the new one.
/// </summary>
public static class ResetPasswordEndpoint
{
    public const string Name = "ResetPassword";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/password/reset", HandleAsync).WithName(Name).AllowAnonymous();

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        ResetPasswordRequest request,
        ICommandHandler<ResetPasswordCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
