using Migrix.Domain.Enums;

namespace Migrix.Application.DTOs;

public sealed class MigrationJobState
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public MigrationRequest Request { get; set; } = new();
    public MigrationStatus Status { get; set; } = MigrationStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int TotalRecords { get; set; }
    public int ProcessedRecords { get; set; }
    public int FailedRecords { get; set; }
    public string? OutputFilePath { get; set; }
    public string? ErrorMessage { get; set; }
    public AppWizardStep LastWizardStep { get; set; } = AppWizardStep.DataSource;
}

public enum AppWizardStep
{
    DataSource = 1,
    DataPreview = 2,
    Mapping = 3,
    Template = 4,
    Export = 5,
    Progress = 6,
    Result = 7
}
