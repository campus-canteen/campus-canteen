using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Notifications.GetMyNotifications;

/// <summary><c>GET /api/v1/me/notifications?page=</c>: the signed-in student's notifications (D70, README §7).</summary>
public static class GetMyNotificationsEndpoint
{
    public const string Name = "GetMyNotifications";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapGet("/notifications", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<Ok<GetMyNotificationsResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetMyNotificationsRequest request,
        ClaimsPrincipal user,
        IQueryHandler<GetMyNotificationsQuery, GetMyNotificationsResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
