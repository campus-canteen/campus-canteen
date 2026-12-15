using CampusCanteen.Api.Features.Waitlists.GetMyWaitlist;
using CampusCanteen.Api.Features.Waitlists.JoinWaitlist;
using CampusCanteen.Api.Features.Waitlists.LeaveWaitlist;

namespace CampusCanteen.Api.Features.Waitlists;

public static class WaitlistsEndpoints
{
    /// <summary>The signed-in student's waitlists for sold-out dishes (D70): <c>/me/waitlist</c>, the student taken from the cookie.</summary>
    public static IEndpointRouteBuilder MapWaitlistsEndpoints(this IEndpointRouteBuilder app)
    {
        var meGroup = app.MapGroup("/me").WithTags("Waitlist");
        GetMyWaitlistEndpoint.Map(meGroup);
        JoinWaitlistEndpoint.Map(meGroup);
        LeaveWaitlistEndpoint.Map(meGroup);
        return app;
    }
}
