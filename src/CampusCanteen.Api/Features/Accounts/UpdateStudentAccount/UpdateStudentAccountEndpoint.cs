using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;

/// <summary><c>PUT /api/v1/accounts/students/{id}</c>: the administrator deactivates or reactivates a student (R18, D68).</summary>
public static class UpdateStudentAccountEndpoint
{
    public const string Name = "UpdateStudentAccount";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/students/{id:guid}", HandleAsync).WithName(Name).RequireAuthorization(Policies.Administrator);

    private static async Task<Results<Ok<StudentAccountResponse>, ProblemHttpResult>> HandleAsync(
        Guid id,
        UpdateStudentAccountRequest request,
        ClaimsPrincipal user,
        ICommandHandler<UpdateStudentAccountCommand, StudentAccountResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(id, user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
