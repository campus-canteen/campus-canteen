using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

using MimeKit;

namespace CampusCanteen.Api.Common.Email;

/// <summary>
/// Email through Gmail's HTTP API (D56): the refresh token of <c>Email:Gmail</c> buys an access token (kept until a
/// minute before it expires), then <c>users.messages.send</c> takes the whole message, base64url-encoded, the same one
/// <see cref="MimeMessageFactory"/> builds for SMTP. The whole email has <c>Email:Gmail:TimeoutSeconds</c>. A refused
/// token, a token answer that is not JSON (a proxy's page), an error status, a network failure or the timeout is
/// <c>Email.SendFailed</c> (503), logged with Google's own words; never the token, the secret or the code.
/// </summary>
public sealed partial class GmailApiEmailSender(
    IHttpClientFactory httpClients, IOptions<EmailOptions> options, TimeProvider time, ILogger<GmailApiEmailSender> logger)
    : IEmailSender, IDisposable
{
    /// <summary>The named <see cref="HttpClient"/> the adapter uses (registered by <see cref="EmailSetup"/>).</summary>
    public const string HttpClientName = "gmail-api";

    private static readonly TimeSpan RefreshEarly = TimeSpan.FromSeconds(60);

    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _accessTokenExpires;

    public async Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var settings = options.Value;
        var gmail = settings.Gmail;
        using var mime = MimeMessageFactory.Create(message, MailboxAddress.Parse(settings.From), time.GetUtcNow());

        // Network time, not the canteen's clock: the deadline runs on the machine's timer whatever TimeProvider says.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(gmail.TimeoutSeconds));
        var http = httpClients.CreateClient(HttpClientName);
        try
        {
            var token = await AccessTokenAsync(http, gmail, deadline.Token);
            return token is null ? EmailErrors.SendFailed : await SendRawAsync(http, gmail, token, mime, deadline.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogSendFailed(logger, "Timeout", $"no answer within {gmail.TimeoutSeconds} s", exception);
            return EmailErrors.SendFailed;
        }
        catch (HttpRequestException exception)
        {
            // The one place an exception becomes a Result: Google is outside the API, and its failure is expected.
            LogSendFailed(logger, "Network", exception.Message, exception);
            return EmailErrors.SendFailed;
        }
    }

    public void Dispose() => _tokenLock.Dispose();

    // The kept access token, or a new one from the refresh token; null when Google refuses (logged).
    private async Task<string?> AccessTokenAsync(HttpClient http, GmailSettings gmail, CancellationToken cancellationToken)
    {
        await _tokenLock.WaitAsync(cancellationToken);
        try
        {
            if (_accessToken is not null && time.GetUtcNow() < _accessTokenExpires - RefreshEarly)
            {
                return _accessToken;
            }

            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = gmail.ClientId,
                ["client_secret"] = gmail.ClientSecret,
                ["refresh_token"] = gmail.RefreshToken,
            });
            using var response = await http.PostAsync(gmail.TokenUri, form, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                // invalid_grant: the refresh token expired (7 days in Testing, D56) or was revoked.
                LogSendFailed(logger, "TokenRefused", $"{(int)response.StatusCode} {TokenError(body)}", null);
                return null;
            }

            var token = ReadToken(body);
            if (token?.AccessToken is not { Length: > 0 } accessToken)
            {
                LogSendFailed(logger, "TokenRefused", "the answer had no access token", null);
                return null;
            }

            _accessToken = accessToken;
            _accessTokenExpires = time.GetUtcNow().AddSeconds(token.ExpiresIn);
            return accessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    private async Task<Result> SendRawAsync(
        HttpClient http, GmailSettings gmail, string accessToken, MimeMessage mime, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream();
        await mime.WriteToAsync(stream, cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post, gmail.SendUri)
        {
            Content = JsonContent.Create(new SendRequest(Base64Url.EncodeToString(stream.ToArray()))),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return Result.Success();
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // Google no longer takes the kept token (revoked early): the next email asks for a new one.
            _accessToken = null;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        LogSendFailed(logger, "SendRefused", $"{(int)response.StatusCode} {SendError(body)}", null);
        return EmailErrors.SendFailed;
    }

    // Google's token answer, or null when the body is not JSON (a proxy or a captive portal answering 200 with a page).
    private static TokenResponse? ReadToken(string body)
    {
        try
        {
            return JsonSerializer.Deserialize<TokenResponse>(body);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Google's token errors: {"error": "invalid_grant", "error_description": "..."}.
    private static string TokenError(string body) =>
        Read(body, root => $"{Text(root, "error")} {Text(root, "error_description")}".Trim());

    // Gmail's errors: {"error": {"code": 403, "message": "...", "status": "PERMISSION_DENIED"}}.
    private static string SendError(string body) =>
        Read(body, root => root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object
            ? $"{Text(error, "status")} {Text(error, "message")}".Trim()
            : "");

    private static string Read(string body, Func<JsonElement, string> describe)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            var described = json.RootElement.ValueKind == JsonValueKind.Object ? describe(json.RootElement) : "";
            return described.Length > 0 ? described : "(no error in the answer)";
        }
        catch (JsonException)
        {
            return "(an answer that is not JSON)";
        }
    }

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    [LoggerMessage(Level = LogLevel.Warning, Message = "An email could not be sent through Gmail's API: {Kind}, {Reply}.")]
    private static partial void LogSendFailed(ILogger logger, string kind, string reply, Exception? exception);

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);

    private sealed record SendRequest([property: JsonPropertyName("raw")] string Raw);
}
