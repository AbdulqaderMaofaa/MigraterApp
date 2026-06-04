namespace Migrix.Application.DTOs;

public sealed record ImportHistoryDto
{
    public Guid Id { get; init; }
    public string JobName { get; init; } = string.Empty;
    public string Server { get; init; } = string.Empty;
    public string Database { get; init; } = string.Empty;
    public string TableName { get; init; } = string.Empty;
    public string? ErpEntity { get; init; }
    public string TemplateId { get; init; } = string.Empty;
    public string? TemplateName { get; init; }
    public string? TemplateVersion { get; init; }
    public string? ErpModule { get; init; }
    public int TotalRecords { get; init; }
    public int ProcessedRecords { get; init; }
    public int FailedRecords { get; init; }
    public bool Success { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime CompletedAt { get; init; }
    public string? OutputFilePath { get; init; }
    public bool FileUploaded { get; init; }
    public string? ProfileName { get; init; }
    public TimeSpan? Duration => CompletedAt - StartedAt;
}
