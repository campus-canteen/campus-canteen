using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Auth.GetMe;
using CampusCanteen.Api.Features.Auth.SignIn;
using CampusCanteen.Api.Features.Auth.SignOut;

namespace CampusCanteen.Api.Features.Auth;

public static class AuthHandlers
{
    /// <summary>Registers every Auth handler by its interface.</summary>
    public static IServiceCollection AddAuthHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<SignInCommand, SignedInAccount>, SignInHandler>();
        services.AddScoped<ICommandHandler<SignOutCommand>, SignOutHandler>();
        services.AddScoped<IQueryHandler<GetMeQuery, AccountResponse>, GetMeHandler>();

        return services;
    }
}
