using Migrix.Domain.Enums;

namespace Migrix.Domain.Entities;

public sealed class MigrationLogEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobId { get; set; }
    public DateTime Timestamp { get; set; }
    public LogLevel Level { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Source { get; set; }
    public string? Exception { get; set; }
    public int? RecordIndex { get; set; }
}
