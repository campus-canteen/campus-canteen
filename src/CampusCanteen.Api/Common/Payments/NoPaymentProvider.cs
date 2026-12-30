using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Common.Payments;

/// <summary><see cref="PaymentMode.Off"/>: no card payments, so both calls answer <c>Payment.Unavailable</c> (503).</summary>
public sealed class NoPaymentProvider : IPaymentProvider
{
    public Task<Result<CardCheckout>> StartCheckoutAsync(CardTopUp topUp, CancellationToken cancellationToken = default) =>
        Task.FromResult<Result<CardCheckout>>(PaymentErrors.Unavailable);

    public Result<PaymentEvent> ReadEvent(string payload, string? signature) => PaymentErrors.Unavailable;
}
