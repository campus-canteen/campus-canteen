using CampusCanteen.Api.Features.Sessions.EndMySession;
using CampusCanteen.Api.Features.Sessions.GetMySessions;
using CampusCanteen.Api.Features.Sessions.SignOutEverywhere;

namespace CampusCanteen.Api.Features.Sessions;

public static class SessionsEndpoints
{
    /// <summary>The signed-in account's sessions (R44): <c>/me/sessions</c>, the account taken from the cookie; every role.</summary>
    public static IEndpointRouteBuilder MapSessionsEndpoints(this IEndpointRouteBuilder app)
    {
        var meGroup = app.MapGroup("/me").WithTags("Sessions");
        GetMySessionsEndpoint.Map(meGroup);
        EndMySessionEndpoint.Map(meGroup);
        SignOutEverywhereEndpoint.Map(meGroup);
        return app;
    }
}
