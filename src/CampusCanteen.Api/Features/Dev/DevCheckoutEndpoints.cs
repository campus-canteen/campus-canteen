using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Payments;
using CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;
using CampusCanteen.Domain.Common;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Dev;

/// <summary>
/// <c>POST /api/v1/dev/checkout/{id}</c> (D67, D81): pays the fake provider's checkout, as Stripe's card fields pay a real
/// one: the provider's signed event goes to the webhook's own handler. Program.cs maps it only in Development with the fake provider; no other environment has it. Open, as Stripe's
/// own is: the id, which only its student was given, is all it needs.
/// </summary>
public static class DevCheckoutEndpoints
{
    public const string Name = "PayDevCheckout";

    public static Error NoCheckout => Error.NotFound("Dev.NoCheckout", "No checkout with this id was opened since the API started.");

    public static IEndpointRouteBuilder MapDevCheckoutEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/dev/checkout").WithTags("Development")
            .MapPost("/{sessionId}", HandleAsync).WithName(Name).AllowAnonymous();
        return app;
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        string sessionId,
        FakePaymentProvider payments,
        ICommandHandler<ConfirmCardTopUpCommand, ConfirmCardTopUpResponse> handler,
        CancellationToken cancellationToken)
    {
        if (payments.Pay(sessionId) is not { } paid)
        {
            return NoCheckout.ToProblem();
        }

        var result = await handler.HandleAsync(new ConfirmCardTopUpCommand(paid.Payload, paid.Signature), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
