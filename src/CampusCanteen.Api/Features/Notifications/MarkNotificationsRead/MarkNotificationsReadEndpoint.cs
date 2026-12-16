using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Notifications.MarkNotificationsRead;

/// <summary><c>POST /api/v1/me/notifications/read</c>: the signed-in student marks notifications read (D70, README §7).</summary>
public static class MarkNotificationsReadEndpoint
{
    public const string Name = "MarkNotificationsRead";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapPost("/notifications/read", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        MarkNotificationsReadRequest request,
        ClaimsPrincipal user,
        ICommandHandler<MarkNotificationsReadCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
