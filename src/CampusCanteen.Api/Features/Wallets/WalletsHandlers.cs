using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;
using CampusCanteen.Api.Features.Wallets.GetMyWallet;
using CampusCanteen.Api.Features.Wallets.PayOutWallet;
using CampusCanteen.Api.Features.Wallets.StartCardTopUp;
using CampusCanteen.Api.Features.Wallets.TopUpWallet;

namespace CampusCanteen.Api.Features.Wallets;

public static class WalletsHandlers
{
    /// <summary>Registers every Wallets handler by its interface. Explicit on purpose: no scanning, no mediator.</summary>
    public static IServiceCollection AddWalletsHandlers(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetMyWalletQuery, GetMyWalletResponse>, GetMyWalletHandler>();
        services.AddScoped<ICommandHandler<TopUpWalletCommand, TopUpWalletResponse>, TopUpWalletHandler>();
        services.AddScoped<ICommandHandler<PayOutWalletCommand, PayOutWalletResponse>, PayOutWalletHandler>();
        services.AddScoped<ICommandHandler<StartCardTopUpCommand, StartCardTopUpResponse>, StartCardTopUpHandler>();
        services.AddScoped<ICommandHandler<ConfirmCardTopUpCommand, ConfirmCardTopUpResponse>, ConfirmCardTopUpHandler>();
        return services;
    }
}
