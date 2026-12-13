using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Accounts.UpdateMyProfile;

/// <summary><c>PUT /api/v1/me/profile</c>: the signed-in account changes its own profile (R36, D68); every role.</summary>
public static class UpdateMyProfileEndpoint
{
    public const string Name = "UpdateMyProfile";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapPut("/profile", HandleAsync).WithName(Name);

    private static async Task<Results<Ok<ProfileResponse>, ProblemHttpResult>> HandleAsync(
        UpdateMyProfileRequest request,
        ClaimsPrincipal user,
        ICommandHandler<UpdateMyProfileCommand, ProfileResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
