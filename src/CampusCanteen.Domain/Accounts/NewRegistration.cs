namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// What a sign-up waiting for its code is made from (R24, D53): the email and name <c>Account.CanCreate</c> accepted, and
/// the hashes of the password and of the code sent (<see cref="IPasswordHasher"/>). <see cref="PendingRegistration.Start"/>
/// normalises the email and the name.
/// </summary>
public sealed record NewRegistration(string Email, string Name, string PasswordHash, string CodeHash);
