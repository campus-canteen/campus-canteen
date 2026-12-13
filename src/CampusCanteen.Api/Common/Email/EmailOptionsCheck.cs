using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Common.Email;

/// <summary>Refuses to start with <see cref="EmailOptions"/> that cannot send, naming every problem.</summary>
internal sealed class EmailOptionsCheck : IValidateOptions<EmailOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        var problems = options.Problems();
        return problems.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problems);
    }
}
