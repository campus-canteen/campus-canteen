using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Wallets.StartCardTopUp;

/// <summary>
/// A student starts a top-up by card (D67): 10 to 500 RON, then the provider opens its checkout page. Nothing is stored and
/// nothing is credited, so there is no save: the money comes in only with the provider's signed event (<c>ConfirmCardTopUp</c>).
/// </summary>
public sealed class StartCardTopUpHandler(IPaymentProvider payments) : ICommandHandler<StartCardTopUpCommand, StartCardTopUpResponse>
{
    public async Task<Result<StartCardTopUpResponse>> HandleAsync(StartCardTopUpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var amount = TopUpRange.Card.Check(command.Amount);
        if (amount.IsFailure)
        {
            return amount.Error;
        }

        var checkout = await payments.StartCheckoutAsync(new CardTopUp(command.StudentId, command.Amount!.Value), cancellationToken);
        return checkout.IsSuccess ? StartCardTopUpResponse.From(checkout.Value) : checkout.Error;
    }
}
