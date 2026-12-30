namespace CampusCanteen.Domain.Wallets;

/// <summary>
/// The card payments of a wallet's top-up (D67), taken in the provider's own card fields (D81): the canteen never sees a card. The API
/// chooses the adapter from <c>Stripe:Mode</c>: Stripe's test mode, a fake one in Development, or none. Expected failures
/// are <see cref="PaymentErrors"/>, never an exception.
/// </summary>
public interface IPaymentProvider
{
    /// <summary>
    /// Opens a checkout for <paramref name="topUp"/> and returns what the browser needs to show its card fields. Nothing is
    /// credited here. Fails with <c>Payment.Unavailable</c> (503) when the provider refuses or cannot be reached.
    /// </summary>
    Task<Result<CardCheckout>> StartCheckoutAsync(CardTopUp topUp, CancellationToken cancellationToken = default);

    /// <summary>
    /// What an event the provider sent says, once its <paramref name="signature"/> is checked against
    /// <paramref name="payload"/> exactly as it arrived. Fails with <c>Payment.InvalidSignature</c> (400).
    /// </summary>
    Result<PaymentEvent> ReadEvent(string payload, string? signature);
}

/// <summary>A top-up a student asked to pay by card: whose wallet, and how much in RON.</summary>
public sealed record CardTopUp(Guid StudentId, decimal Amount);

/// <summary>
/// An open checkout (D81): the <paramref name="ClientSecret"/> lets the browser pay this one checkout and nothing else.
/// <paramref name="PublishableKey"/> names the provider's account to its script; <c>null</c> with the fake provider, which has
/// no card fields and whose client secret is the checkout's id.
/// </summary>
public sealed record CardCheckout(string ClientSecret, string? PublishableKey);

/// <summary>A top-up the provider says is paid. <paramref name="SessionId"/> is its checkout's id, so it is credited once.</summary>
public sealed record PaidTopUp(string SessionId, Guid StudentId, decimal Amount);

/// <summary>A signed event. <paramref name="TopUp"/> is <c>null</c> when it has no paid top-up of ours to credit.</summary>
public sealed record PaymentEvent(PaidTopUp? TopUp)
{
    public static PaymentEvent NothingToCredit { get; } = new((PaidTopUp?)null);
}
