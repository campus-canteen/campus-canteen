namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Keeps every email it is asked to send (D53); <see cref="NextError"/> fails the next one, as a mail server that refuses.</summary>
public sealed class FakeEmailSender : IEmailSender
{
    private readonly List<EmailMessage> _sent = [];

    public IReadOnlyList<EmailMessage> Sent => _sent;

    public Error? NextError { get; set; }

    public Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (NextError is { } error)
        {
            NextError = null;
            return Task.FromResult<Result>(error);
        }

        _sent.Add(message);
        return Task.FromResult(Result.Success());
    }
}
