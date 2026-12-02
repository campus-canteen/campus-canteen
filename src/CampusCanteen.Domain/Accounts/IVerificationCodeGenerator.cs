namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// Makes the 6-digit sign-up codes (R24, D53). The API uses a cryptographic random generator; the unit tests a fake
/// that says which code comes next.
/// </summary>
public interface IVerificationCodeGenerator
{
    /// <summary>Six digits, zeros kept (<c>"004217"</c>).</summary>
    string Next();
}
