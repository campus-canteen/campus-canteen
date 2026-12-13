using CampusCanteen.Api.Features.Accounts.ChangePassword;
using CampusCanteen.Api.Features.Accounts.CreateStaffAccount;
using CampusCanteen.Api.Features.Accounts.DeleteMyAccount;
using CampusCanteen.Api.Features.Accounts.GetMyData;
using CampusCanteen.Api.Features.Accounts.GetMyProfile;
using CampusCanteen.Api.Features.Accounts.GetStaffAccounts;
using CampusCanteen.Api.Features.Accounts.GetStudentAccounts;
using CampusCanteen.Api.Features.Accounts.ResetPassword;
using CampusCanteen.Api.Features.Accounts.ResetStaffPassword;
using CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;
using CampusCanteen.Api.Features.Accounts.SendRegistrationCode;
using CampusCanteen.Api.Features.Accounts.UpdateMyProfile;
using CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;
using CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;
using CampusCanteen.Api.Features.Accounts.VerifyRegistration;

namespace CampusCanteen.Api.Features.Accounts;

public static class AccountsEndpoints
{
    /// <summary>Route group for the Accounts resource (under the API version group).</summary>
    public static IEndpointRouteBuilder MapAccountsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/accounts").WithTags("Accounts");

        // Sign-up with a verified university email (R23, R24, D53); the old POST /register was retired with it (EV2).
        SendRegistrationCodeEndpoint.Map(group);
        VerifyRegistrationEndpoint.Map(group);

        // A student who forgot the password resets it with an emailed code (R25, D58); both open and revealing nothing.
        SendPasswordResetCodeEndpoint.Map(group);
        ResetPasswordEndpoint.Map(group);

        // The administrator's staff accounts (R18).
        GetStaffAccountsEndpoint.Map(group);
        CreateStaffAccountEndpoint.Map(group);
        UpdateStaffAccountEndpoint.Map(group);
        ResetStaffPasswordEndpoint.Map(group);

        // The administrator's students: the list, and deactivating or reactivating one (R18 widened by D68).
        GetStudentAccountsEndpoint.Map(group);
        UpdateStudentAccountEndpoint.Map(group);

        // Every signed-in account changes its own password (R26, D58): /me/password, the account taken from the cookie.
        var me = app.MapGroup("/me").WithTags("Accounts");
        ChangePasswordEndpoint.Map(me);

        // D68: the profile (every role), and a student's own data and the account's deletion.
        GetMyProfileEndpoint.Map(me);
        UpdateMyProfileEndpoint.Map(me);
        GetMyDataEndpoint.Map(me);
        DeleteMyAccountEndpoint.Map(me);

        return app;
    }
}
