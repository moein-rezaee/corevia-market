using System.Collections.Concurrent;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;
using IOFile = System.IO.File;

namespace Logging.Core.File;

internal sealed class CoreviaFileLoggerProvider : ILoggerProvider
{
    private const long DefaultMaxLogBytes = 50 * 1024 * 1024;
    private const int DefaultRetainedFileCount = 0;
    private readonly ConcurrentDictionary<string, CoreviaFileLogger> _loggers = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _logPath;
    private readonly long _maxLogBytes;
    private readonly int _retainedFileCount;
    private StreamWriter _writer;
    private readonly object _sync = new();

    public CoreviaFileLoggerProvider(string logDirectory)
    {
        Directory.CreateDirectory(logDirectory);
        _logPath = Path.Combine(logDirectory, "service.log");
        _maxLogBytes = ReadPositiveLong("COREVIA_LOG_MAX_BYTES", DefaultMaxLogBytes);
        _retainedFileCount = (int)ReadNonNegativeLong("COREVIA_LOG_RETENTION", DefaultRetainedFileCount);
        NormalizeExistingLog();
        _writer = CreateWriter();
        WriteLine($"{DateTimeOffset.UtcNow:o} [Information] Logging.Core.File.CoreviaFileLoggerProvider: Service file logging initialized at {_logPath}; maxBytes={_maxLogBytes}; retention={_retainedFileCount}");
    }

    public ILogger CreateLogger(string categoryName)
    {
        return _loggers.GetOrAdd(categoryName, category => new CoreviaFileLogger(category, WriteLine));
    }

    public void Dispose()
    {
        lock (_sync)
        {
            _writer.Dispose();
        }
    }

    private void WriteLine(string message)
    {
        lock (_sync)
        {
            var bytes = Encoding.UTF8.GetByteCount(message) + Environment.NewLine.Length;
            if (_writer.BaseStream.Length + bytes > _maxLogBytes)
            {
                Rotate();
            }

            _writer.WriteLine(message);
        }
    }

    private StreamWriter CreateWriter()
    {
        var stream = new FileStream(_logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        return new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
    }

    private void NormalizeExistingLog()
    {
        if (!IOFile.Exists(_logPath) || new FileInfo(_logPath).Length <= _maxLogBytes)
        {
            return;
        }

        // A previous runtime may have written without rotation. Do not wait for
        // the next application log entry to reclaim an already oversized file.
        if (_retainedFileCount == 0)
        {
            IOFile.Delete(_logPath);
            return;
        }

        RotateExistingFile();
    }

    private void RotateExistingFile()
    {
        for (var index = _retainedFileCount - 1; index >= 1; index--)
        {
            var source = $"{_logPath}.{index}";
            var target = $"{_logPath}.{index + 1}";
            if (IOFile.Exists(target)) IOFile.Delete(target);
            if (IOFile.Exists(source)) IOFile.Move(source, target);
        }

        var firstArchive = $"{_logPath}.1";
        if (IOFile.Exists(firstArchive)) IOFile.Delete(firstArchive);
        IOFile.Move(_logPath, firstArchive);
    }

    private void Rotate()
    {
        _writer.Dispose();
        if (_retainedFileCount == 0)
        {
            if (IOFile.Exists(_logPath)) IOFile.Delete(_logPath);
            _writer = CreateWriter();
            return;
        }

        RotateExistingFile();
        _writer = CreateWriter();
    }

    private static long ReadPositiveLong(string variableName, long fallback)
    {
        return long.TryParse(Environment.GetEnvironmentVariable(variableName), out var value) && value > 0
            ? value
            : fallback;
    }

    private static long ReadNonNegativeLong(string variableName, long fallback)
    {
        return long.TryParse(Environment.GetEnvironmentVariable(variableName), out var value) && value >= 0
            ? value
            : fallback;
    }
}
