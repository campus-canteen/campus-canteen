using System.Buffers;
using System.Collections.Concurrent;
using System.Net.Sockets;

using MimeKit;

using SmtpServer;
using SmtpServer.Authentication;
using SmtpServer.Protocol;
using SmtpServer.Storage;

using SmtpHost = SmtpServer.SmtpServer;
using SmtpServices = SmtpServer.ComponentModel.ServiceProvider;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>
/// A real SMTP server on a free localhost port, in the test's own process (D55), so the API's MailKit adapter is tested
/// end to end with no network: no TLS (<c>Email:Smtp:Security</c> <c>None</c>), sign-in required and checked against
/// <see cref="UserName"/> and <see cref="Password"/>, and every accepted message kept in <see cref="Messages"/>.
/// <see cref="Silent"/> instead accepts connections and never answers, as a stuck server does;
/// <see cref="RefusingMessages"/> refuses every message after sign-in; <see cref="DroppingTheLineAtQuit"/> is a
/// hand-scripted server with no sign-in that takes the message, then closes the line instead of answering QUIT.
/// </summary>
public sealed class TestSmtpServer : IDisposable
{
    public const string UserName = "canteen-test";
    public const string Password = "test-app-password";

    private readonly CancellationTokenSource _stop = new();
    private readonly ConcurrentQueue<MimeMessage> _messages = new();
    private readonly TcpListener? _silent;
    private readonly Task _running;

    private TestSmtpServer(bool acceptsSignIn, bool silent, bool acceptsMessages = true, bool dropsAtQuit = false)
    {
        Port = FreePort();
        if (silent || dropsAtQuit)
        {
            _silent = new TcpListener(IPAddress.Loopback, Port);
            _silent.Start();
            _running = dropsAtQuit ? AnswerUntilQuitAsync(_silent, _stop.Token) : HoldConnectionsAsync(_silent, _stop.Token);
            return;
        }

        var options = new SmtpServerOptionsBuilder()
            .ServerName("localhost")
            .Endpoint(endpoint => endpoint
                .Endpoint(new IPEndPoint(IPAddress.Loopback, Port))
                .AllowUnsecureAuthentication(true)
                .AuthenticationRequired(true))
            .Build();
        var services = new SmtpServices();
        services.Add(new Store(_messages, acceptsMessages));
        services.Add(new Authenticator(acceptsSignIn));
        _running = new SmtpHost(options, services).StartAsync(_stop.Token);
        WaitUntilListening(Port);
    }

    public int Port { get; }

    /// <summary>Every message the server accepted, in order.</summary>
    public IReadOnlyCollection<MimeMessage> Messages => _messages;

    /// <summary>Accepts sign-in with <see cref="UserName"/> and <see cref="Password"/>, and every message after it.</summary>
    public static TestSmtpServer Accepting() => new(acceptsSignIn: true, silent: false);

    /// <summary>Refuses every sign-in, as Gmail does a wrong app password.</summary>
    public static TestSmtpServer RefusingSignIn() => new(acceptsSignIn: false, silent: false);

    /// <summary>Accepts the connection and never says a word.</summary>
    public static TestSmtpServer Silent() => new(acceptsSignIn: false, silent: true);

    /// <summary>Accepts sign-in, then refuses every message with 554, as a server does a recipient it will not take.</summary>
    public static TestSmtpServer RefusingMessages() => new(acceptsSignIn: true, silent: false, acceptsMessages: false);

    /// <summary>Asks for no sign-in, takes the message, then closes the line without answering QUIT.</summary>
    public static TestSmtpServer DroppingTheLineAtQuit() => new(acceptsSignIn: false, silent: false, dropsAtQuit: true);

    /// <summary>The API's settings that send through this server, with a timeout of <paramref name="timeoutSeconds"/>.</summary>
    public (string, string)[] Settings(int timeoutSeconds = 15) =>
    [
        ("Email:Mode", "Smtp"),
        ("Email:Smtp:Host", "127.0.0.1"),
        ("Email:Smtp:Port", Port.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        ("Email:Smtp:Security", "None"),
        ("Email:Smtp:TimeoutSeconds", timeoutSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        ("Email:Smtp:UserName", UserName),
        ("Email:Smtp:Password", Password),
    ];

    public void Dispose()
    {
        _stop.Cancel();
        _silent?.Stop();
        // The server stops on the token; how it ends (cancelled or faulted by the closed socket) is not the test's business.
        _ = _running.ContinueWith(_ => { }, TaskScheduler.Default).Wait(TimeSpan.FromSeconds(5));
        _stop.Dispose();
    }

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    private static void WaitUntilListening(int port)
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (waited.Elapsed < TimeSpan.FromSeconds(10))
        {
            try
            {
                using var probe = new TcpClient();
                probe.Connect(IPAddress.Loopback, port);
                return;
            }
            catch (SocketException)
            {
                Thread.Sleep(20);
            }
        }

        throw new InvalidOperationException($"The test SMTP server did not listen on port {port}.");
    }

    private static async Task HoldConnectionsAsync(TcpListener listener, CancellationToken stop)
    {
        var held = new List<TcpClient>();
        try
        {
            while (!stop.IsCancellationRequested)
            {
                held.Add(await listener.AcceptTcpClientAsync(stop));
            }
        }
        finally
        {
            held.ForEach(client => client.Dispose());
        }
    }

    // One connection, answered line by line: just enough SMTP for MailKit to send one message without signing in.
    private static async Task AnswerUntilQuitAsync(TcpListener listener, CancellationToken stop)
    {
        using var client = await listener.AcceptTcpClientAsync(stop);
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream);
        using var writer = new StreamWriter(stream) { AutoFlush = true, NewLine = "\r\n" };
        await writer.WriteLineAsync("220 localhost ready");
        var inData = false;
        while (await reader.ReadLineAsync(stop) is { } line)
        {
            if (inData)
            {
                inData = line != ".";
                if (!inData)
                {
                    await writer.WriteLineAsync("250 queued");
                }

                continue;
            }

            if (line.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            inData = line.StartsWith("DATA", StringComparison.OrdinalIgnoreCase);
            await writer.WriteLineAsync(inData ? "354 go ahead" : line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase) ? "250 localhost" : "250 ok");
        }
    }

    private sealed class Store(ConcurrentQueue<MimeMessage> messages, bool accepts) : IMessageStore
    {
        public Task<SmtpResponse> SaveAsync(
            ISessionContext context, IMessageTransaction transaction, ReadOnlySequence<byte> buffer, CancellationToken cancellationToken)
        {
            if (!accepts)
            {
                return Task.FromResult(new SmtpResponse(SmtpReplyCode.TransactionFailed, "Message refused (SYNTHETIC)"));
            }

            using var stream = new MemoryStream(buffer.ToArray());
            messages.Enqueue(MimeMessage.Load(stream, cancellationToken));
            return Task.FromResult(SmtpResponse.Ok);
        }
    }

    private sealed class Authenticator(bool accepts) : IUserAuthenticator
    {
        public Task<bool> AuthenticateAsync(ISessionContext context, string user, string password, CancellationToken cancellationToken) =>
            Task.FromResult(accepts && user == UserName && password == Password);
    }
}
