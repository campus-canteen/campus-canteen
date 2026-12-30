using CampusCanteen.Domain.Wallets;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Common.Payments;

/// <summary>Registers the <see cref="IPaymentProvider"/> that <c>Stripe:Mode</c> names (D67), refused at startup when unusable.</summary>
public static partial class PaymentSetup
{
    public static IServiceCollection AddCanteenPayments(this IServiceCollection services)
    {
        services.AddOptions<PaymentOptions>()
            .BindConfiguration(PaymentOptions.SectionName)
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<PaymentOptions>, PaymentOptionsCheck>();

        // Every adapter is registered and the mode picks one when it is first asked for, as for email (EmailSetup).
        services.AddSingleton<StripeEventReader>();
        services.AddHttpClient(StripePaymentProvider.HttpClientName);
        services.AddSingleton<StripePaymentProvider>();
        services.AddSingleton<FakePaymentProvider>();
        services.AddSingleton<NoPaymentProvider>();
        services.AddSingleton<IPaymentProvider>(provider => ModeOf(provider) switch
        {
            PaymentMode.Test => provider.GetRequiredService<StripePaymentProvider>(),
            PaymentMode.Fake => provider.GetRequiredService<FakePaymentProvider>(),
            _ => provider.GetRequiredService<NoPaymentProvider>(),
        });

        return services;
    }

    /// <summary>Whether the fake provider takes the payments (Development), the only case its checkout route is mapped in.</summary>
    public static bool UsesFakeProvider(IServiceProvider provider) => ModeOf(provider) == PaymentMode.Fake;

    /// <summary>One line at startup saying who takes card payments; never a key.</summary>
    public static void LogPaymentSettings(IServiceProvider provider)
    {
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(PaymentSetup).FullName!);
        LogMode(logger, ModeOf(provider) switch
        {
            PaymentMode.Test => "through Stripe Checkout in test mode, test cards only",
            PaymentMode.Fake => "by the fake provider, whose checkout always succeeds",
            _ => "off",
        });
    }

    private static PaymentMode ModeOf(IServiceProvider provider) => provider.GetRequiredService<IOptions<PaymentOptions>>().Value.Mode;

    [LoggerMessage(Level = LogLevel.Information, Message = "Card top-ups: {Provider} (D67).")]
    private static partial void LogMode(ILogger logger, string provider);
}
