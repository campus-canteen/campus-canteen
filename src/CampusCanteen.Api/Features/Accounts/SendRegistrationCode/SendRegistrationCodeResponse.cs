using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.SendRegistrationCode;

/// <summary>
/// Where the code went and its times (UTC): when it stops working, and when a new one may be asked for (R24). The code
/// itself is only in the email.
/// </summary>
public sealed record SendRegistrationCodeResponse(string Email, DateTime ExpiresAt, DateTime ResendAt)
{
    public static SendRegistrationCodeResponse From(PendingRegistration registration, VerificationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(registration);
        return new(registration.Email, registration.ExpiresAtUtc, registration.ResendAtUtc(policy));
    }
}
