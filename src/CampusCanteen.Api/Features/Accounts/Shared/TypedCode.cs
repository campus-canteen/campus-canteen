using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.Shared;

/// <summary>
/// Whether a code someone typed is the emailed one (R24, R25), shared by <c>VerifyRegistration</c> and
/// <c>ResetPassword</c>: six ASCII digits, spaces around them ignored, that match the stored hash. Anything else typed as
/// the code is simply wrong, with no hint, and is never hashed.
/// </summary>
public static class TypedCode
{
    public const int Length = 6;

    public static bool Matches(IPasswordHasher hasher, string codeHash, string? code)
    {
        ArgumentNullException.ThrowIfNull(hasher);

        var typed = code?.Trim();
        return typed is { Length: Length } && typed.All(char.IsAsciiDigit) && hasher.Verify(codeHash, typed);
    }
}
