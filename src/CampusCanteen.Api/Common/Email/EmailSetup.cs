using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Common.Email;

/// <summary>Registers the <see cref="IEmailSender"/> that <c>Email:Mode</c> names (D53), refused at startup when unusable.</summary>
public static class EmailSetup
{
    public static IServiceCollection AddCanteenEmail(this IServiceCollection services)
    {
        services.AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.SectionName)
            .Validate(
                options => options.IsValid(),
                "Email needs a From, and Email:Smtp a Host and a Port (Mode Smtp) or Email:PickupDirectory (Mode PickupFolder).")
            .ValidateOnStart();

        // Both adapters are registered and the mode picks one when it is first asked for, so a test host's settings,
        // applied after this runs, still choose.
        services.AddSingleton<SmtpEmailSender>();
        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<EmailOptions>>().Value;
            var root = provider.GetRequiredService<IHostEnvironment>().ContentRootPath;
            var directory = Path.GetFullPath(Path.Combine(root, options.PickupDirectory));
            return new PickupFolderMailbox(directory, options.From, provider.GetRequiredService<TimeProvider>());
        });
        services.AddSingleton<IEmailSender>(provider =>
            UsesPickupFolder(provider)
                ? provider.GetRequiredService<PickupFolderMailbox>()
                : provider.GetRequiredService<SmtpEmailSender>());

        return services;
    }

    /// <summary>Whether email goes to the pickup folder (Development), the only case the development route is mapped in.</summary>
    public static bool UsesPickupFolder(IServiceProvider provider) =>
        provider.GetRequiredService<IOptions<EmailOptions>>().Value.Mode == EmailMode.PickupFolder;
}
