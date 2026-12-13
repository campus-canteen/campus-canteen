namespace CampusCanteen.Api.Features.Wallets.StartCardTopUp;

/// <summary>Where the browser goes to pay: Stripe's page, or in Development a path of this API.</summary>
public sealed record StartCardTopUpResponse(Uri CheckoutUrl)
{
    public static StartCardTopUpResponse From(Uri checkoutUrl) => new(checkoutUrl);
}
