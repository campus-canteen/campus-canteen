namespace CampusCanteen.Api.Features.Accounts.CreateStaffAccount;

public sealed record CreateStaffAccountRequest(string? Email, string? Name, string? Password, string? Role)
{
    public CreateStaffAccountCommand ToCommand() => new(Email, Name, Password, Role);
}
