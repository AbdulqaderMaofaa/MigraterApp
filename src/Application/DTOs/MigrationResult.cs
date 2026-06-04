using Migrix.Domain.Enums;

namespace Migrix.Application.DTOs;

public sealed record MigrationResult
{
    public Guid JobId { get; init; }
    public string JobName { get; init; } = string.Empty;
    public MigrationStatus Status { get; init; }
    public bool Success => Status == MigrationStatus.Completed || Status == MigrationStatus.PartiallyCompleted;
    public int TotalRecords { get; init; }
    public int ProcessedRecords { get; init; }
    public int FailedRecords { get; init; }
    public string? OutputFilePath { get; init; }
    public bool FileUploaded { get; init; }
    public string? ErrorMessage { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public TimeSpan? Duration => CompletedAt.HasValue ? CompletedAt.Value - StartedAt : null;
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
    public IReadOnlyList<MigrationErrorDetail> Errors { get; init; } = Array.Empty<MigrationErrorDetail>();
}

public sealed record MigrationErrorDetail
{
    public int? RecordIndex { get; init; }
    public string Field { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? SourceValue { get; init; }
    public string? Exception { get; init; }
}
