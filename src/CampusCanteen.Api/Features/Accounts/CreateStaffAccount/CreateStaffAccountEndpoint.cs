using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.CreateStaffAccount;

/// <summary><c>POST /api/v1/accounts/staff</c>: the administrator makes a staff account (R18).</summary>
public static class CreateStaffAccountEndpoint
{
    public const string Name = "CreateStaffAccount";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/staff", HandleAsync).WithName(Name).RequireAuthorization(Policies.Administrator);

    private static async Task<Results<Created<StaffAccountResponse>, ProblemHttpResult>> HandleAsync(
        CreateStaffAccountRequest request,
        ClaimsPrincipal user,
        ICommandHandler<CreateStaffAccountCommand, StaffAccountResponse> handler,
        CancellationToken cancellationToken)
    {
        // No Location header: there is no route for one account; GET /api/v1/accounts/staff lists it.
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Created((string?)null, result.Value) : result.Error.ToProblem();
    }
}
