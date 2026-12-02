namespace CampusCanteen.Api.Features.Accounts.VerifyRegistration;

public sealed record VerifyRegistrationCommand(string? Email, string? Code);
