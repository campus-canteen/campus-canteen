using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.SendRegistrationCode;

/// <summary>
/// <c>POST /api/v1/accounts/register/code</c>: a student starts signing up and gets a code by email (R23, R24, D53).
/// Open: nobody has an account yet. 202: nothing exists to point at until the code is verified.
/// </summary>
public static class SendRegistrationCodeEndpoint
{
    public const string Name = "SendRegistrationCode";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/register/code", HandleAsync).WithName(Name).AllowAnonymous();

    private static async Task<Results<Accepted<SendRegistrationCodeResponse>, ProblemHttpResult>> HandleAsync(
        SendRegistrationCodeRequest request,
        ICommandHandler<SendRegistrationCodeCommand, SendRegistrationCodeResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.Accepted((string?)null, result.Value) : result.Error.ToProblem();
    }
}
