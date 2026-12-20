using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Sessions.EndMySession;
using CampusCanteen.Api.Features.Sessions.GetMySessions;
using CampusCanteen.Api.Features.Sessions.SignOutEverywhere;

namespace CampusCanteen.Api.Features.Sessions;

public static class SessionsHandlers
{
    public static IServiceCollection AddSessionsHandlers(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetMySessionsQuery, GetMySessionsResponse>, GetMySessionsHandler>();
        services.AddScoped<ICommandHandler<EndMySessionCommand>, EndMySessionHandler>();
        services.AddScoped<ICommandHandler<SignOutEverywhereCommand>, SignOutEverywhereHandler>();
        return services;
    }
}
