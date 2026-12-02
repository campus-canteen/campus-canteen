using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using MimeKit;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Google's two endpoints for the Gmail adapter (D56), answered by a real HTTP server on a free localhost port in the
/// test's own process: the token endpoint (a refresh token for an access token) and <c>users.messages.send</c>. It keeps
/// every token request's form and every message sent, decoded from <c>raw</c> with the bearer it came with. The API is
/// pointed at it by <see cref="Settings"/>.
/// </summary>
public sealed class TestGmailApi : IAsyncDisposable
{
    public const string ClientId = "test-client.apps.googleusercontent.com";
    public const string ClientSecret = "test-client-secret";
    public const string RefreshToken = "1//test-refresh-token";

    private readonly WebApplication _app;
    private readonly ConcurrentQueue<IReadOnlyDictionary<string, string>> _tokenRequests = new();
    private readonly ConcurrentQueue<SentMessage> _sent = new();
    private readonly Behaviour _behaviour;
    private int _tokensIssued;
    private int _sendsRefused;

    private TestGmailApi(Behaviour behaviour)
    {
        _behaviour = behaviour;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        _app = builder.Build();
        _app.Urls.Add("http://127.0.0.1:0");
        _app.MapPost("/token", TokenAsync);
        _app.MapPost("/send", SendAsync);
        _app.StartAsync().GetAwaiter().GetResult();
        var address = _app.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses.Single();
        BaseUri = new Uri(address);
    }

    private enum Behaviour
    {
        Accepting,
        RefusingTheToken,
        AnsweringTheTokenWithAPage,
        FailingTheSend,
        RefusingTheFirstSendAsUnauthorised,
        Silent,
    }

    public Uri BaseUri { get; }

    /// <summary>Each token request's form fields, in order.</summary>
    public IReadOnlyCollection<IReadOnlyDictionary<string, string>> TokenRequests => _tokenRequests;

    /// <summary>Every message Gmail accepted, in order.</summary>
    public IReadOnlyCollection<SentMessage> Sent => _sent;

    /// <summary>Gives access tokens <c>access-1</c>, <c>access-2</c>… and accepts every message sent with one.</summary>
    public static TestGmailApi Accepting() => new(Behaviour.Accepting);

    /// <summary>Refuses the refresh token, as Google does an expired or revoked one (<c>invalid_grant</c>).</summary>
    public static TestGmailApi RefusingTheToken() => new(Behaviour.RefusingTheToken);

    /// <summary>Answers the token request with 200 and an HTML page, as a proxy or a captive portal does.</summary>
    public static TestGmailApi AnsweringTheTokenWithAPage() => new(Behaviour.AnsweringTheTokenWithAPage);

    /// <summary>Gives a token, then fails every send with a 500.</summary>
    public static TestGmailApi FailingTheSend() => new(Behaviour.FailingTheSend);

    /// <summary>Answers the first send with a 401 (a token revoked early), then accepts.</summary>
    public static TestGmailApi RefusingTheFirstSendAsUnauthorised() => new(Behaviour.RefusingTheFirstSendAsUnauthorised);

    /// <summary>Never answers the token request.</summary>
    public static TestGmailApi Silent() => new(Behaviour.Silent);

    /// <summary>The API's settings that send through this server, with a timeout of <paramref name="timeoutSeconds"/>.</summary>
    public (string, string)[] Settings(int timeoutSeconds = 15) =>
    [
        ("Email:Mode", "GmailApi"),
        ("Email:Gmail:ClientId", ClientId),
        ("Email:Gmail:ClientSecret", ClientSecret),
        ("Email:Gmail:RefreshToken", RefreshToken),
        ("Email:Gmail:TimeoutSeconds", timeoutSeconds.ToString(CultureInfo.InvariantCulture)),
        ("Email:Gmail:TokenUri", new Uri(BaseUri, "/token").ToString()),
        ("Email:Gmail:SendUri", new Uri(BaseUri, "/send").ToString()),
    ];

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }

    private async Task<IResult> TokenAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var form = await request.ReadFormAsync(cancellationToken);
        _tokenRequests.Enqueue(form.ToDictionary(field => field.Key, field => field.Value.ToString()));
        if (_behaviour == Behaviour.Silent)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        if (_behaviour == Behaviour.RefusingTheToken)
        {
            return Results.Json(new { error = "invalid_grant", error_description = "Token has been expired or revoked." }, statusCode: 400);
        }

        if (_behaviour == Behaviour.AnsweringTheTokenWithAPage)
        {
            return Results.Content("<!DOCTYPE html><html><body>Sign in to the network</body></html>", "text/html");
        }

        var number = Interlocked.Increment(ref _tokensIssued);
        return Results.Json(new { access_token = $"access-{number}", expires_in = 3599, token_type = "Bearer", scope = "https://www.googleapis.com/auth/gmail.send" });
    }

    private async Task<IResult> SendAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (_behaviour == Behaviour.FailingTheSend)
        {
            return Results.Json(new { error = new { code = 500, message = "Backend Error", status = "INTERNAL" } }, statusCode: 500);
        }

        if (_behaviour == Behaviour.RefusingTheFirstSendAsUnauthorised && Interlocked.Increment(ref _sendsRefused) == 1)
        {
            return Results.Json(new { error = new { code = 401, message = "Invalid Credentials", status = "UNAUTHENTICATED" } }, statusCode: 401);
        }

        using var body = await JsonDocument.ParseAsync(request.Body, cancellationToken: cancellationToken);
        var raw = Base64Url.DecodeFromChars(body.RootElement.GetProperty("raw").GetString());
        using var stream = new MemoryStream(raw);
        var message = await MimeMessage.LoadAsync(stream, cancellationToken);
        _sent.Enqueue(new SentMessage(request.Headers.Authorization.ToString(), message));
        return Results.Json(new { id = $"message-{_sent.Count}", threadId = "thread" });
    }

    /// <summary>A message Gmail accepted, and the <c>Authorization</c> header it came with.</summary>
    public sealed record SentMessage(string Authorization, MimeMessage Message);
}
