using Serilog;
using Serilog.Events;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;

namespace Migrix.Infrastructure.Logging;

public sealed class SerilogMigrationLogger : IMigrationLogger, IDisposable
{
    private readonly ILogger _logger;
    private readonly LogEntryBuffer _buffer;
    private readonly string _logPath;

    public SerilogMigrationLogger(IStorageService? storage = null)
    {
        _logPath = storage?.LogsPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Migrix", "Logs");

        Directory.CreateDirectory(_logPath);

        _logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console(
                restrictedToMinimumLevel: LogEventLevel.Information,
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.File(
                path: Path.Combine(_logPath, "migration-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        _buffer = new LogEntryBuffer();
    }

    public void Log(LogLevel level, string message, string? source = null,
        string? exception = null, int? recordIndex = null)
    {
        var mappedLevel = MapLevel(level);
        var enriched = source != null
            ? $"[{source}] {message}"
            : message;

        if (recordIndex.HasValue)
            enriched = $"[Record {recordIndex.Value}] {enriched}";

        _logger.Write(mappedLevel, exception != null
            ? $"{enriched}{Environment.NewLine}{exception}"
            : enriched);

        _buffer.Add(new LogEntryDto
        {
            Timestamp = DateTime.UtcNow,
            Level = level,
            Message = message,
            Source = source,
            Exception = exception
        });
    }

    public void LogDebug(string message, string? source = null)
        => Log(LogLevel.Debug, message, source);

    public void LogInfo(string message, string? source = null)
        => Log(LogLevel.Info, message, source);

    public void LogWarning(string message, string? source = null)
        => Log(LogLevel.Warning, message, source);

    public void LogError(string message, string? source = null, string? exception = null)
        => Log(LogLevel.Error, message, source, exception);

    public void LogFatal(string message, string? source = null, string? exception = null)
        => Log(LogLevel.Fatal, message, source, exception);

    public IReadOnlyList<LogEntryDto> GetRecentLogs(int count = 100)
        => _buffer.GetRecent(count);

    public void Flush()
    {
        Serilog.Log.CloseAndFlush();
    }

    public void Dispose()
    {
        Flush();
    }

    private static LogEventLevel MapLevel(LogLevel level) => level switch
    {
        LogLevel.Debug => LogEventLevel.Debug,
        LogLevel.Info => LogEventLevel.Information,
        LogLevel.Warning => LogEventLevel.Warning,
        LogLevel.Error => LogEventLevel.Error,
        LogLevel.Fatal => LogEventLevel.Fatal,
        _ => LogEventLevel.Information
    };
}

internal sealed class LogEntryBuffer
{
    private readonly List<LogEntryDto> _entries = [];
    private readonly object _lock = new();

    public void Add(LogEntryDto entry)
    {
        lock (_lock)
        {
            _entries.Add(entry);
            if (_entries.Count > 10000)
                _entries.RemoveRange(0, _entries.Count - 10000);
        }
    }

    public IReadOnlyList<LogEntryDto> GetRecent(int count)
    {
        lock (_lock)
        {
            return _entries.TakeLast(count).ToList().AsReadOnly();
        }
    }
}
