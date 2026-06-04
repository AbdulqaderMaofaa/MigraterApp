using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;

namespace Migrix.Domain.Entities;

public sealed class MigrationJob(string name, string legacyTableName, string erpEntityName,
    string templateId, ConnectionConfig connectionConfig, ExportMode exportMode,
    int totalRecords = 0)
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = name;
    public string LegacyTableName { get; private set; } = legacyTableName;
    public string ErpEntityName { get; private set; } = erpEntityName;
    public string TemplateId { get; private set; } = templateId;
    public MigrationStatus Status { get; private set; } = MigrationStatus.Pending;
    public ExportMode ExportMode { get; private set; } = exportMode;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public int TotalRecords { get; private set; } = totalRecords;
    public int ProcessedRecords { get; private set; }
    public int FailedRecords { get; private set; }
    public string? OutputFilePath { get; private set; }
    public string? ErrorMessage { get; private set; }
    public IReadOnlyList<MigrationLogEntry> LogEntries => _logEntries.AsReadOnly();
    public ConnectionConfig ConnectionConfig { get; private set; } = connectionConfig;

    private readonly List<MigrationLogEntry> _logEntries = [];

    public void Start(int? totalRecords = null)
    {
        Status = MigrationStatus.Extracting;
        StartedAt = DateTime.UtcNow;
        if (totalRecords.HasValue)
            TotalRecords = totalRecords.Value;
        AddLogEntry("Migration started.", Domain.Enums.LogLevel.Info);
    }

    public void UpdateProgress(int processed, int failed, MigrationStatus status)
    {
        ProcessedRecords = processed;
        FailedRecords = failed;
        Status = status;
    }

    public void Complete(string? outputPath = null)
    {
        Status = FailedRecords > 0 ? MigrationStatus.PartiallyCompleted : MigrationStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        OutputFilePath = outputPath;
        AddLogEntry($"Migration completed. Processed: {ProcessedRecords}, Failed: {FailedRecords}",
            Domain.Enums.LogLevel.Info);
    }

    public void Fail(string errorMessage)
    {
        Status = MigrationStatus.Failed;
        ErrorMessage = errorMessage;
        CompletedAt = DateTime.UtcNow;
        AddLogEntry($"Migration failed: {errorMessage}", Domain.Enums.LogLevel.Error);
    }

    public void AddLogEntry(string message, Domain.Enums.LogLevel level)
    {
        _logEntries.Add(new MigrationLogEntry
        {
            Timestamp = DateTime.UtcNow,
            Level = level,
            Message = message,
            JobId = Id
        });
    }
}
