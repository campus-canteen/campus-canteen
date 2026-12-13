using System.Net;

using CampusCanteen.Api.Common;
using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CampusCanteen.Api.IntegrationTests.Common;

/// <summary>
/// HTTPS outside Development (D69, the teacher's review MAJ-01): the redirect, HSTS, the Secure cookie and the forwarded
/// scheme, on a host running as Production with the deployed default (<see cref="CanteenApiFactory.HttpsAsDeployed"/>);
/// and Development left as it was. HSTS skips <c>localhost</c>, so the requests go to <c>canteen.example</c>.
/// </summary>
public sealed class HttpsTests : IDisposable
{
    private const string OpenRoute = "/api/v1/canteen/settings";
    private const string Email = "manager-https@test.example";
    private static readonly (string Key, string Value) Production = (WebHostDefaults.EnvironmentKey, "Production");
    private static readonly (string Key, string Value) Development = (WebHostDefaults.EnvironmentKey, "Development");

    private readonly List<IDisposable> _owned = [];

    [Fact]
    public async Task Given_Production_When_RequestingOverHttp_Then_RedirectsToTheSameUrlOnHttps()
    {
        var client = ClientOf(Factory(Production, CanteenApiFactory.HttpsAsDeployed), "http://canteen.example");

        var response = await client.GetAsync(OpenRoute);

        response.StatusCode.Should().Be(HttpStatusCode.TemporaryRedirect);
        response.Headers.Location.Should().Be(new Uri($"https://canteen.example{OpenRoute}"));
        response.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
    }

    [Fact]
    public async Task Given_Production_When_RequestingOverHttps_Then_AnswersWithStrictTransportSecurity()
    {
        var client = ClientOf(Factory(Production, CanteenApiFactory.HttpsAsDeployed), "https://canteen.example");

        var response = await client.GetAsync(OpenRoute);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.GetValues("Strict-Transport-Security").Should().Equal($"max-age={(int)HttpsSetup.HstsMaxAge.TotalSeconds}");
    }

    [Fact]
    public async Task Given_Production_When_SigningIn_Then_TheCookieIsSecureHttpOnlyAndStrict()
    {
        var factory = Factory(Production, CanteenApiFactory.HttpsAsDeployed);
        var account = await factory.AddAccountAsync(Email, AccountRole.Manager);
        var client = ClientOf(factory, "https://canteen.example");

        var response = await client.SignInAsync(Email, CanteenApiFactoryBase.TestPassword);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cookie = response.Headers.GetValues("Set-Cookie").Single().ToLowerInvariant();
        cookie.Should().Contain("secure").And.Contain("httponly").And.Contain("samesite=strict");
        (await factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().CountAsync(a => a.Id == account.Id))).Should().Be(1);
    }

    [Fact]
    public async Task Given_Development_When_RequestingAndSigningInOverHttp_Then_NothingRedirectsAndTheCookieIsNotSecure()
    {
        var factory = Factory(Development, CanteenApiFactory.HttpsAsDeployed);
        await factory.AddAccountAsync(Email, AccountRole.Manager);
        var client = ClientOf(factory, "http://canteen.example");

        var settings = await client.GetAsync(OpenRoute);
        var signIn = await client.SignInAsync(Email, CanteenApiFactoryBase.TestPassword);

        settings.StatusCode.Should().Be(HttpStatusCode.OK);
        settings.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
        signIn.StatusCode.Should().Be(HttpStatusCode.OK);
        signIn.Headers.GetValues("Set-Cookie").Single().ToLowerInvariant().Should().Contain("httponly").And.NotContain("secure");
    }

    [Theory]
    [InlineData("10.0.0.5", StatusCodes.Status200OK, true)]
    [InlineData("10.0.0.9", StatusCodes.Status307TemporaryRedirect, false)]
    public async Task Given_ForwardedHeadersFromOneProxy_When_ASenderSaysHttps_Then_OnlyThatProxyIsBelieved(
        string sender, int expectedStatus, bool expectHsts)
    {
        var factory = Factory(
            Production,
            CanteenApiFactory.HttpsAsDeployed,
            ("ForwardedHeaders:Enabled", "true"),
            ("ForwardedHeaders:KnownProxies:0", "10.0.0.5"));

        var context = await factory.Server.SendAsync(request =>
        {
            request.Request.Scheme = "http";
            request.Request.Host = new HostString("canteen.example");
            request.Request.Path = OpenRoute;
            request.Request.Headers["X-Forwarded-Proto"] = "https";
            request.Request.Headers["X-Forwarded-For"] = "203.0.113.7";
            request.Connection.RemoteIpAddress = IPAddress.Parse(sender);
        });

        context.Response.StatusCode.Should().Be(expectedStatus);
        context.Response.Headers.ContainsKey("Strict-Transport-Security").Should().Be(expectHsts);
    }

    private CanteenApiFactory Factory(params (string Key, string Value)[] settings)
    {
        var factory = new CanteenApiFactory(settings);
        _owned.Add(factory);
        return factory;
    }

    private HttpClient ClientOf(CanteenApiFactory factory, string baseAddress)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(baseAddress),
            AllowAutoRedirect = false,
            HandleCookies = false,
        });
        _owned.Add(client);
        return client;
    }

    public void Dispose()
    {
        _owned.AsEnumerable().Reverse().ToList().ForEach(owned => owned.Dispose());
    }
}
