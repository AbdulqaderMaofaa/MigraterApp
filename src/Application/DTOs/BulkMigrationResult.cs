using Migrix.Domain.Enums;

namespace Migrix.Application.DTOs;

public sealed record BulkMigrationResult
{
    public Guid JobId { get; init; }
    public MigrationStatus Status { get; init; }
    public string OutputDirectory { get; init; } = string.Empty;
    public int SucceededCount { get; init; }
    public int FailedCount { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public IReadOnlyList<BulkExportItemResult> Items { get; init; } = Array.Empty<BulkExportItemResult>();
    public bool Success => Status is MigrationStatus.Completed or MigrationStatus.PartiallyCompleted;
}

public sealed record BulkExportItemResult
{
    public string ProfileName { get; init; } = string.Empty;
    public string ViewName { get; init; } = string.Empty;
    public string? FilePath { get; init; }
    public MigrationStatus Status { get; init; }
    public int RecordCount { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed record BulkProgressInfo
{
    public int CurrentIndex { get; init; }
    public int TotalSources { get; init; }
    public string ProfileName { get; init; } = string.Empty;
    public string ViewName { get; init; } = string.Empty;
    public string Stage { get; init; } = string.Empty;
    public string? StatusMessage { get; init; }
    public double Percentage => TotalSources > 0 ? (double)CurrentIndex / TotalSources * 100 : 0;
}
