using Migrix.Domain.ValueObjects;

namespace Migrix.Domain.Entities;

public sealed class ImportHistoryRecord(
    string jobName,
    SourceIdentity source,
    string templateId,
    int totalRecords,
    int processedRecords,
    int failedRecords,
    bool success,
    DateTime startedAt,
    DateTime completedAt,
    string? outputFilePath,
    bool fileUploaded,
    string? profileName = null,
    string? templateName = null,
    string? templateVersion = null,
    string? erpModule = null,
    Guid? jobId = null)
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid? JobId { get; private set; } = jobId;
    public string JobName { get; private set; } = jobName;
    public SourceIdentity Source { get; private set; } = source;
    public string TemplateId { get; private set; } = templateId;
    public string? TemplateName { get; private set; } = templateName;
    public string? TemplateVersion { get; private set; } = templateVersion;
    public string? ErpModule { get; private set; } = erpModule;
    public int TotalRecords { get; private set; } = totalRecords;
    public int ProcessedRecords { get; private set; } = processedRecords;
    public int FailedRecords { get; private set; } = failedRecords;
    public bool Success { get; private set; } = success;
    public DateTime StartedAt { get; private set; } = startedAt;
    public DateTime CompletedAt { get; private set; } = completedAt;
    public string? OutputFilePath { get; private set; } = outputFilePath;
    public bool FileUploaded { get; private set; } = fileUploaded;
    public string? ProfileName { get; private set; } = profileName;
}
