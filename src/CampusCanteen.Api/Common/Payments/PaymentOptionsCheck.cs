using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Common.Payments;

/// <summary>
/// Refuses to start with <see cref="PaymentOptions"/> that cannot be used, naming every problem, and with the fake provider
/// outside Development: its checkout gives money away (D67).
/// </summary>
internal sealed class PaymentOptionsCheck(IHostEnvironment environment) : IValidateOptions<PaymentOptions>
{
    public ValidateOptionsResult Validate(string? name, PaymentOptions options)
    {
        var problems = options.Problems().ToList();
        if (options.Mode == PaymentMode.Fake && !environment.IsDevelopment())
        {
            problems.Add("Stripe:Mode Fake is for Development only.");
        }

        return problems.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problems);
    }
}
