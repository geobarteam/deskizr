using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Deskizr.Test.Integration;

/// <summary>The API's log lines from a given level up, each kept as its level, its message and its exception's type.</summary>
public sealed class CollectingLog(LogLevel minimum) : ILoggerProvider, ILogger
{
    private readonly ConcurrentQueue<string> _lines = new();

    /// <summary>Each line as <c>Level: message</c>, followed by <c> [ExceptionType]</c> when the line carries an exception.</summary>
    public IReadOnlyCollection<string> Lines => _lines;

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= minimum;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        if (IsEnabled(logLevel))
        {
            _lines.Enqueue($"{logLevel}: {formatter(state, exception)}{(exception is null ? string.Empty : $" [{exception.GetType().Name}]")}");
        }
    }

    public void Dispose()
    {
    }
}
