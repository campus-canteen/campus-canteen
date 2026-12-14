using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.ChangePassword;
using CampusCanteen.Api.Features.Accounts.CreateStaffAccount;
using CampusCanteen.Api.Features.Accounts.DeleteMyAccount;
using CampusCanteen.Api.Features.Accounts.GetMyData;
using CampusCanteen.Api.Features.Accounts.GetMyProfile;
using CampusCanteen.Api.Features.Accounts.GetStaffAccounts;
using CampusCanteen.Api.Features.Accounts.GetStudentAccounts;
using CampusCanteen.Api.Features.Accounts.ResetPassword;
using CampusCanteen.Api.Features.Accounts.ResetStaffPassword;
using CampusCanteen.Api.Features.Accounts.SeedAccounts;
using CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;
using CampusCanteen.Api.Features.Accounts.SendRegistrationCode;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Accounts.UpdateMyProfile;
using CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;
using CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;
using CampusCanteen.Api.Features.Accounts.VerifyRegistration;

namespace CampusCanteen.Api.Features.Accounts;

public static class AccountsHandlers
{
    /// <summary>Registers every Accounts handler by its interface, and the seed's settings. Explicit on purpose: no scanning.</summary>
    public static IServiceCollection AddAccountsHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<SendRegistrationCodeCommand, SendRegistrationCodeResponse>, SendRegistrationCodeHandler>();
        services.AddScoped<ICommandHandler<VerifyRegistrationCommand, AccountResponse>, VerifyRegistrationHandler>();
        services.AddScoped<ICommandHandler<SeedAccountsCommand, int>, SeedAccountsHandler>();
        services.AddScoped<IQueryHandler<GetStaffAccountsQuery, IReadOnlyList<StaffAccountResponse>>, GetStaffAccountsHandler>();
        services.AddScoped<ICommandHandler<CreateStaffAccountCommand, StaffAccountResponse>, CreateStaffAccountHandler>();
        services.AddScoped<ICommandHandler<UpdateStaffAccountCommand, StaffAccountResponse>, UpdateStaffAccountHandler>();
        services.AddScoped<ICommandHandler<ResetStaffPasswordCommand>, ResetStaffPasswordHandler>();
        services.AddScoped<ICommandHandler<ChangePasswordCommand, SignedInAccount>, ChangePasswordHandler>();
        services.AddScoped<ICommandHandler<SendPasswordResetCodeCommand>, SendPasswordResetCodeHandler>();
        services.AddScoped<ICommandHandler<ResetPasswordCommand>, ResetPasswordHandler>();

        // D68: the profile, the student's own data and the administrator's students.
        services.AddScoped<IQueryHandler<GetMyProfileQuery, ProfileResponse>, GetMyProfileHandler>();
        services.AddScoped<ICommandHandler<UpdateMyProfileCommand, ProfileResponse>, UpdateMyProfileHandler>();
        services.AddScoped<IQueryHandler<GetMyDataQuery, GetMyDataResponse>, GetMyDataHandler>();
        services.AddScoped<ICommandHandler<DeleteMyAccountCommand>, DeleteMyAccountHandler>();
        services.AddScoped<IQueryHandler<GetStudentAccountsQuery, GetStudentAccountsResponse>, GetStudentAccountsHandler>();
        services.AddScoped<ICommandHandler<UpdateStudentAccountCommand, StudentAccountResponse>, UpdateStudentAccountHandler>();
        services.AddOptions<AccountSeedOptions>().BindConfiguration(AccountSeedOptions.SectionName);

        // R23, R24 (D53): the student email domains and the code's settings, refused at startup when unusable.
        services.AddOptions<StudentSignUpOptions>()
            .BindConfiguration(StudentSignUpOptions.SectionName)
            .Validate(
                options => options.IsValid(),
                $"{StudentSignUpOptions.SectionName}:{nameof(StudentSignUpOptions.StudentEmailDomains)} needs at least one domain "
                    + "without '@', and Accounts:Verification positive times and 1 to 10 attempts.")
            .ValidateOnStart();

        return services;
    }
}
