using Microsoft.Extensions.Logging;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// An <see cref="ILogger{T}"/> that keeps every message at every level, formatted, in <see cref="Messages"/>. A handler's
/// <c>[LoggerMessage]</c> writes only when its level is enabled, so <c>NullLogger</c> never reaches its body.
/// </summary>
public sealed class RecordingLogger<T> : ILogger<T>
{
    private readonly List<(LogLevel Level, string Message)> _messages = [];

    public IReadOnlyList<(LogLevel Level, string Message)> Messages => _messages;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        _messages.Add((logLevel, formatter(state, exception)));
    }
}
