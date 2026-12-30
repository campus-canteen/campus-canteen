using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Wallets.StartCardTopUp;

/// <summary>What the browser needs to show the provider's card fields (D81); no key with Development's fake provider.</summary>
public sealed record StartCardTopUpResponse(string ClientSecret, string? PublishableKey)
{
    public static StartCardTopUpResponse From(CardCheckout checkout) => new(checkout.ClientSecret, checkout.PublishableKey);
}
