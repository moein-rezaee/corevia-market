using Microsoft.Extensions.Logging;

namespace Logging.Core.File;

internal sealed class CoreviaFileLogger(string categoryName, Action<string> writeLine) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var message = formatter(state, exception);
        if (string.IsNullOrWhiteSpace(message) && exception is null)
        {
            return;
        }

        var line = $"{DateTimeOffset.UtcNow:o} [{logLevel}] {categoryName}";
        if (eventId.Id != 0 || !string.IsNullOrWhiteSpace(eventId.Name))
        {
            line += $" ({eventId.Id}:{eventId.Name})";
        }

        line += $": {message}";
        writeLine(line);

        if (exception is not null)
        {
            writeLine(exception.ToString());
        }
    }
}
