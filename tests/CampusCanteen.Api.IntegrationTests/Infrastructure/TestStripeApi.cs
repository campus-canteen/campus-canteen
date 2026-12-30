using System.Collections.Concurrent;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Stripe's <c>POST /v1/checkout/sessions</c> (D67), answered by a real HTTP server on a free localhost port in the test's
/// own process, through Stripe's real library. It keeps every request's form and authorization.
/// </summary>
public sealed class TestStripeApi : IAsyncDisposable
{
    public const string ClientSecret = "cs_test_1_secret_tests";

    private readonly WebApplication _app;
    private readonly ConcurrentQueue<(string Authorization, IReadOnlyDictionary<string, string> Form)> _requests = new();

    private TestStripeApi(Func<CancellationToken, Task<IResult>> answer)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        _app = builder.Build();
        _app.Urls.Add("http://127.0.0.1:0");
        _app.MapPost("/v1/checkout/sessions", async (HttpRequest request, CancellationToken cancellationToken) =>
        {
            var form = await request.ReadFormAsync(cancellationToken);
            _requests.Enqueue((request.Headers.Authorization.ToString(), form.ToDictionary(field => field.Key, field => field.Value.ToString())));
            return await answer(cancellationToken);
        });
        _app.StartAsync().GetAwaiter().GetResult();
        Address = _app.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses.Single();
    }

    public string Address { get; }

    public IReadOnlyCollection<(string Authorization, IReadOnlyDictionary<string, string> Form)> Requests => _requests;

    /// <summary>Opens a session whose client secret is <see cref="ClientSecret"/>.</summary>
    public static TestStripeApi Accepting() => Answering(Session(ClientSecret));

    /// <summary>Opens a session with no client secret, as Stripe does for one paid on its own page.</summary>
    public static TestStripeApi WithNoClientSecret() => Answering(Session(null));

    /// <summary>Refuses the key, repeating part of it in the message, as Stripe does.</summary>
    public static TestStripeApi RefusingTheKey() => Answering(Results.Json(
        new { error = new { type = "invalid_request_error", code = "api_key_invalid", message = "Invalid API Key provided: sk_test_*ests" } }, statusCode: 401));

    /// <summary>Answers 200 with an HTML page, as a proxy or a captive portal does.</summary>
    public static TestStripeApi AnsweringWithAPage() => Answering(Results.Content("<!DOCTYPE html><html></html>", "text/html"));

    public static TestStripeApi Silent() => new(async cancellationToken =>
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return Results.Empty;
    });

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }

    private static TestStripeApi Answering(IResult result) => new(_ => Task.FromResult(result));

    private static IResult Session(string? clientSecret) => Results.Json(new { id = "cs_test_1", @object = "checkout.session", livemode = false, client_secret = clientSecret });
}
