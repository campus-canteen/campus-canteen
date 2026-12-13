using CampusCanteen.Api.Features.Wallets.GetMyWallet;
using CampusCanteen.Api.Features.Wallets.PayOutWallet;
using CampusCanteen.Api.Features.Wallets.TopUpWallet;

namespace CampusCanteen.Api.Features.Wallets;

public static class WalletsEndpoints
{
    /// <summary>The counter's top-ups and payouts under <c>/wallets</c>, and the student's own wallet at <c>/me/wallet</c> (D66).</summary>
    public static IEndpointRouteBuilder MapWalletsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/wallets").WithTags("Wallets");
        TopUpWalletEndpoint.Map(group);
        PayOutWalletEndpoint.Map(group);

        // The signed-in student's own wallet: /me/wallet, the student taken from the cookie (README §7, D42).
        var meGroup = app.MapGroup("/me").WithTags("Wallets");
        GetMyWalletEndpoint.Map(meGroup);
        return app;
    }
}
