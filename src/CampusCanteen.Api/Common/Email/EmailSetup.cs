using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Common.Email;

/// <summary>Registers the <see cref="IEmailSender"/> that <c>Email:Mode</c> names (D53, D55, D56), refused at startup when unusable.</summary>
public static partial class EmailSetup
{
    public static IServiceCollection AddCanteenEmail(this IServiceCollection services)
    {
        services.AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.SectionName)
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsCheck>();

        // Every adapter is registered and the mode picks one when it is first asked for, so a test host's settings,
        // applied after this runs, still choose.
        services.AddSingleton<SmtpEmailSender>();
        services.AddHttpClient(GmailApiEmailSender.HttpClientName);
        services.AddSingleton<GmailApiEmailSender>();
        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<EmailOptions>>().Value;
            var root = provider.GetRequiredService<IHostEnvironment>().ContentRootPath;
            var directory = Path.GetFullPath(Path.Combine(root, options.PickupDirectory));
            return new PickupFolderMailbox(directory, options.From, provider.GetRequiredService<TimeProvider>());
        });
        services.AddSingleton<IEmailSender>(provider =>
            provider.GetRequiredService<IOptions<EmailOptions>>().Value.Mode switch
            {
                EmailMode.PickupFolder => provider.GetRequiredService<PickupFolderMailbox>(),
                EmailMode.GmailApi => provider.GetRequiredService<GmailApiEmailSender>(),
                _ => provider.GetRequiredService<SmtpEmailSender>(),
            });

        return services;
    }

    /// <summary>Whether email goes to the pickup folder (Development), the only case the development route is mapped in.</summary>
    public static bool UsesPickupFolder(IServiceProvider provider) =>
        provider.GetRequiredService<IOptions<EmailOptions>>().Value.Mode == EmailMode.PickupFolder;

    /// <summary>One line at startup saying where email goes: the mode, and for SMTP the server and the user or for Gmail's API the address it calls; never a password, secret or token.</summary>
    public static void LogEmailSettings(IServiceProvider provider)
    {
        var options = provider.GetRequiredService<IOptions<EmailOptions>>().Value;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(EmailSetup).FullName!);
        if (options.Mode == EmailMode.PickupFolder)
        {
            LogPickupFolder(logger, options.PickupDirectory);
            return;
        }

        if (options.Mode == EmailMode.GmailApi)
        {
            LogGmailApi(logger, options.Gmail.SendUri);
            return;
        }

        var user = string.IsNullOrEmpty(options.Smtp.UserName) ? "(none)" : options.Smtp.UserName;
        LogSmtp(logger, options.Smtp.Host, options.Smtp.Port, options.Smtp.Security, user);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Email: written to the pickup folder {Directory}, not sent (D53).")]
    private static partial void LogPickupFolder(ILogger logger, string directory);

    [LoggerMessage(Level = LogLevel.Information, Message = "Email: sent through Gmail's API at {SendUri}, with the OAuth client and refresh token of Email:Gmail (D56).")]
    private static partial void LogGmailApi(ILogger logger, Uri sendUri);

    [LoggerMessage(Level = LogLevel.Information, Message = "Email: sent through SMTP {Host}:{Port} ({Security}) as user {User}.")]
    private static partial void LogSmtp(ILogger logger, string host, int port, SmtpSecurity security, string user);
}
