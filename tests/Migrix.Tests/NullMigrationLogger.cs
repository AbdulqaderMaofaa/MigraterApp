using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;

namespace Migrix.Tests;

internal sealed class NullMigrationLogger : IMigrationLogger
{
    public void Log(LogLevel level, string message, string? source = null, string? exception = null, int? recordIndex = null) { }
    public void LogDebug(string message, string? source = null) { }
    public void LogInfo(string message, string? source = null) { }
    public void LogWarning(string message, string? source = null) { }
    public void LogError(string message, string? source = null, string? exception = null) { }
    public void LogFatal(string message, string? source = null, string? exception = null) { }
    public IReadOnlyList<LogEntryDto> GetRecentLogs(int count = 100) => [];
    public void Flush() { }
}
