using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Waitlists.GetMyWaitlist;
using CampusCanteen.Api.Features.Waitlists.JoinWaitlist;
using CampusCanteen.Api.Features.Waitlists.LeaveWaitlist;
using CampusCanteen.Api.Features.Waitlists.Shared;

namespace CampusCanteen.Api.Features.Waitlists;

public static class WaitlistsHandlers
{
    public static IServiceCollection AddWaitlistsHandlers(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetMyWaitlistQuery, GetMyWaitlistResponse>, GetMyWaitlistHandler>();
        services.AddScoped<ICommandHandler<JoinWaitlistCommand>, JoinWaitlistHandler>();
        services.AddScoped<ICommandHandler<LeaveWaitlistCommand>, LeaveWaitlistHandler>();

        // D70: CancelOrder, UpdateOrder and UpdateDailyMenu tell the waiting students when a dish is back.
        services.AddScoped<WaitlistNotifier>();
        return services;
    }
}
