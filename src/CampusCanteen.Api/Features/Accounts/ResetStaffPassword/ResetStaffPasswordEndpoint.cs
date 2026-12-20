using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.ResetStaffPassword;

/// <summary><c>PUT /api/v1/accounts/staff/{id}/password</c>: the administrator gives a staff account a new password (R26, D58).</summary>
public static class ResetStaffPasswordEndpoint
{
    public const string Name = "ResetStaffPassword";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/staff/{id:guid}/password", HandleAsync).WithName(Name).RequireAuthorization(Policies.Administrator);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id,
        ResetStaffPasswordRequest request,
        ClaimsPrincipal user,
        ICommandHandler<ResetStaffPasswordCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(id, user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
