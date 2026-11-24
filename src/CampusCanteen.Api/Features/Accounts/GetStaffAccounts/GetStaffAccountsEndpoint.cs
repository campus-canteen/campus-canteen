using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.GetStaffAccounts;

/// <summary><c>GET /api/v1/accounts/staff</c>: the canteen staff accounts, for the administrator (R18).</summary>
public static class GetStaffAccountsEndpoint
{
    public const string Name = "GetStaffAccounts";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/staff", HandleAsync).WithName(Name).RequireAuthorization(Policies.Administrator);

    private static async Task<Results<Ok<IReadOnlyList<StaffAccountResponse>>, ProblemHttpResult>> HandleAsync(
        IQueryHandler<GetStaffAccountsQuery, IReadOnlyList<StaffAccountResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetStaffAccountsQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
