using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;

/// <summary>
/// <c>POST /api/v1/payments/stripe/webhook</c>: Stripe says a checkout is paid (README §7, D67). Open, since Stripe has no
/// account here: the signature over the body is what lets an event in.
/// </summary>
public static class ConfirmCardTopUpEndpoint
{
    public const string Name = "ConfirmCardTopUp";

    /// <summary>Stripe's events are a few KB; anyone may post here, so a body is read only up to this size.</summary>
    private const long MaxBodyBytes = 256 * 1024;

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/stripe/webhook", HandleAsync).WithName(Name).AllowAnonymous().WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes));

    private static async Task<Results<Ok<ConfirmCardTopUpResponse>, ProblemHttpResult>> HandleAsync(
        ConfirmCardTopUpRequest request,
        ICommandHandler<ConfirmCardTopUpCommand, ConfirmCardTopUpResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
