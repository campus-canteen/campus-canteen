namespace CampusCanteen.Api.Features.Accounts.VerifyRegistration;

public sealed record VerifyRegistrationRequest(string? Email, string? Code)
{
    public VerifyRegistrationCommand ToCommand() => new(Email, Code);
}
