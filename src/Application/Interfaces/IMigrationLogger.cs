using Migrix.Domain.Enums;

namespace Migrix.Application.Interfaces;

public interface IMigrationLogger
{
    void Log(LogLevel level, string message, string? source = null, string? exception = null, int? recordIndex = null);
    void LogDebug(string message, string? source = null);
    void LogInfo(string message, string? source = null);
    void LogWarning(string message, string? source = null);
    void LogError(string message, string? source = null, string? exception = null);
    void LogFatal(string message, string? source = null, string? exception = null);
    IReadOnlyList<LogEntryDto> GetRecentLogs(int count = 100);
    void Flush();
}

public sealed record LogEntryDto
{
    public DateTime Timestamp { get; init; }
    public LogLevel Level { get; init; }
    public string Message { get; init; } = string.Empty;
    public string? Source { get; init; }
    public string? Exception { get; init; }
}
