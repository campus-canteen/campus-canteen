using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Payments;
using CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;
using CampusCanteen.Domain.Common;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Dev;

/// <summary>
/// <c>GET /api/v1/dev/checkout/{id}</c> (D67): the fake provider's checkout page. It is paid as soon as the browser opens
/// it: the provider's signed event goes to the webhook's own handler, then the browser goes back to the wallet page, as from
/// Stripe. Program.cs maps it only in Development with the fake provider; no other environment has it. Open, as Stripe's
/// page is: the id, which only its student was given, is all it needs.
/// </summary>
public static class DevCheckoutEndpoints
{
    public const string Name = "PayDevCheckout";

    public static Error NoCheckout => Error.NotFound("Dev.NoCheckout", "No checkout with this id was opened since the API started.");

    public static IEndpointRouteBuilder MapDevCheckoutEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/dev/checkout").WithTags("Development")
            .MapGet("/{sessionId}", HandleAsync).WithName(Name).AllowAnonymous();
        return app;
    }

    private static async Task<Results<RedirectHttpResult, ProblemHttpResult>> HandleAsync(
        string sessionId,
        FakePaymentProvider payments,
        ICommandHandler<ConfirmCardTopUpCommand, ConfirmCardTopUpResponse> handler,
        IOptions<PaymentOptions> options,
        CancellationToken cancellationToken)
    {
        if (payments.Pay(sessionId) is not { } paid)
        {
            return NoCheckout.ToProblem();
        }

        var result = await handler.HandleAsync(new ConfirmCardTopUpCommand(paid.Payload, paid.Signature), cancellationToken);
        return result.IsSuccess ? TypedResults.Redirect(options.Value.ReturnTo("done")) : result.Error.ToProblem();
    }
}
