using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.GetStudentAccounts;

/// <summary><c>GET /api/v1/accounts/students?search=&amp;page=</c>: the administrator's student list (R18, D68).</summary>
public static class GetStudentAccountsEndpoint
{
    public const string Name = "GetStudentAccounts";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/students", HandleAsync).WithName(Name).RequireAuthorization(Policies.Administrator);

    private static async Task<Results<Ok<GetStudentAccountsResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetStudentAccountsRequest request,
        IQueryHandler<GetStudentAccountsQuery, GetStudentAccountsResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
