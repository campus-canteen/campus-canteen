using CampusCanteen.Api.Features.Accounts.CreateStaffAccount;
using CampusCanteen.Api.Features.Accounts.GetStaffAccounts;
using CampusCanteen.Api.Features.Accounts.RegisterStudent;
using CampusCanteen.Api.Features.Accounts.SendRegistrationCode;
using CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;
using CampusCanteen.Api.Features.Accounts.VerifyRegistration;

namespace CampusCanteen.Api.Features.Accounts;

public static class AccountsEndpoints
{
    /// <summary>Route group for the Accounts resource (under the API version group).</summary>
    public static IEndpointRouteBuilder MapAccountsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/accounts").WithTags("Accounts");

        RegisterStudentEndpoint.Map(group);

        // Sign-up with a verified university email (R23, R24, D53).
        SendRegistrationCodeEndpoint.Map(group);
        VerifyRegistrationEndpoint.Map(group);

        // The administrator's staff accounts (R18).
        GetStaffAccountsEndpoint.Map(group);
        CreateStaffAccountEndpoint.Map(group);
        UpdateStaffAccountEndpoint.Map(group);

        return app;
    }
}
