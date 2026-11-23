using CampusCanteen.Api.Features.Auth.GetMe;
using CampusCanteen.Api.Features.Auth.SignIn;
using CampusCanteen.Api.Features.Auth.SignOut;

namespace CampusCanteen.Api.Features.Auth;

public static class AuthEndpoints
{
    /// <summary>Route group for signing in and out (D42), under the API version group.</summary>
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth").WithTags("Auth");

        SignInEndpoint.Map(group);
        SignOutEndpoint.Map(group);
        GetMeEndpoint.Map(group);

        return app;
    }
}
