using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Hands out the codes it is given, in order, then repeats the last one (R24), so a test knows the code the email holds.</summary>
public sealed class FakeVerificationCodes(params string[] codes) : IVerificationCodeGenerator
{
    private readonly Queue<string> _codes = new(codes.Length > 0 ? codes : ["123456"]);
    private string _last = codes.Length > 0 ? codes[^1] : "123456";

    public string Next()
    {
        _last = _codes.TryDequeue(out var code) ? code : _last;
        return _last;
    }
}
