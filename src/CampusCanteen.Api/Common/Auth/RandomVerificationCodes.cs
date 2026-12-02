using System.Globalization;
using System.Security.Cryptography;

using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Common.Auth;

/// <summary>The sign-up codes (R24, D53): six digits from the operating system's cryptographic random generator.</summary>
public sealed class RandomVerificationCodes : IVerificationCodeGenerator
{
    public string Next() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
}
