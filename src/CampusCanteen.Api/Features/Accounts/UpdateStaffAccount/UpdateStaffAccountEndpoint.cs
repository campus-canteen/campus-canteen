using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;

/// <summary>
/// <c>PUT /api/v1/accounts/staff/{id}</c>: the administrator changes a staff account's role or whether it is active (R18).
/// A field left out keeps its value.
/// </summary>
public static class UpdateStaffAccountEndpoint
{
    public const string Name = "UpdateStaffAccount";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/staff/{id:guid}", HandleAsync).WithName(Name).RequireAuthorization(Policies.Administrator);

    private static async Task<Results<Ok<StaffAccountResponse>, ProblemHttpResult>> HandleAsync(
        Guid id,
        UpdateStaffAccountRequest request,
        ClaimsPrincipal user,
        ICommandHandler<UpdateStaffAccountCommand, StaffAccountResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(id, user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
