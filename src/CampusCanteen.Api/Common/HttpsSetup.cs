using System.Net;

using Microsoft.AspNetCore.HttpOverrides;

namespace CampusCanteen.Api.Common;

/// <summary>
/// HTTPS outside Development (D69, the teacher's review MAJ-01): plain HTTP is redirected to HTTPS, every HTTPS answer
/// carries <c>Strict-Transport-Security</c> and the sign-in cookie is always <c>Secure</c> (<see cref="Auth.AuthSetup"/>).
/// Development keeps plain <c>http://localhost:5080</c> (the dev server's proxy, the end-to-end tests, Newman).
/// Behind a reverse proxy that ends TLS, the client's scheme is read from <c>X-Forwarded-Proto</c>, and only from the
/// proxies and networks configured under <c>ForwardedHeaders</c>: trusting every sender would let anyone fake it.
/// </summary>
public static class HttpsSetup
{
    /// <summary>How long a browser keeps to HTTPS after an answer (HSTS).</summary>
    public static readonly TimeSpan HstsMaxAge = TimeSpan.FromDays(180);

    /// <summary>
    /// <c>Security:RequireHttps</c> when set, otherwise true everywhere but Development. The integration tests set it to
    /// false: their test server speaks plain HTTP (their <c>Testing</c> environment is not a deployment).
    /// </summary>
    public static bool RequiresHttps(IConfiguration configuration, IHostEnvironment environment) =>
        configuration.GetValue<bool?>("Security:RequireHttps") ?? !environment.IsDevelopment();

    public static IServiceCollection AddCanteenHttps(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHsts(options => options.MaxAge = HstsMaxAge);

        // The middleware does not read this key by itself (only HTTPS_PORT, HTTPS_PORTS and the server's addresses): without
        // a port it logs a warning and redirects nothing, which the first test run showed.
        services.AddHttpsRedirection(options => options.HttpsPort = configuration.GetValue<int?>("HttpsRedirection:HttpsPort"));
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            // Only the configured senders: never the defaults' loopback, which a proxy on this machine would share
            // with anything else running here.
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var proxy in configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
            {
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            }

            foreach (var network in configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [])
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            }
        });
        return services;
    }

    /// <summary>
    /// First in the pipeline: the forwarded scheme (when <c>ForwardedHeaders:Enabled</c>), then, when HTTPS is required,
    /// HSTS and the redirect to <c>HttpsRedirection:HttpsPort</c> (appsettings.json: 443).
    /// </summary>
    public static WebApplication UseCanteenHttps(this WebApplication app, bool requireHttps)
    {
        if (app.Configuration.GetValue<bool>("ForwardedHeaders:Enabled"))
        {
            app.UseForwardedHeaders();
        }

        if (requireHttps)
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        return app;
    }
}
