namespace CampusCanteen.Domain.Wallets;

public static class PaymentErrors
{
    /// <summary>No provider is set up, or it refused or could not be reached (D67, 503). Nothing was paid or credited.</summary>
    public static Error Unavailable => Error.Unavailable(
        "Payment.Unavailable", "Card payments are not available now. Try again in a few minutes, or top up at the counter.");

    /// <summary>The event is not signed by the provider, or its signature is too old (D67, 400).</summary>
    public static Error InvalidSignature => Error.Validation(
        "Payment.InvalidSignature", "The event's signature is missing, wrong or too old.");
}
