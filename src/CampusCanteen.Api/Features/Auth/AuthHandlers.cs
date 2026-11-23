using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Auth.GetMe;
using CampusCanteen.Api.Features.Auth.SignIn;

namespace CampusCanteen.Api.Features.Auth;

public static class AuthHandlers
{
    /// <summary>Registers every Auth handler by its interface (sign-out has none: it only clears the cookie).</summary>
    public static IServiceCollection AddAuthHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<SignInCommand, AccountResponse>, SignInHandler>();
        services.AddScoped<IQueryHandler<GetMeQuery, AccountResponse>, GetMeHandler>();

        return services;
    }
}
