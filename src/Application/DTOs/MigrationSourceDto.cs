namespace Migrix.Application.DTOs;

public sealed record MigrationSourceDto
{
    public string SourceId { get; init; } = string.Empty;
    public string ProfileName { get; init; } = string.Empty;
    public string ViewName { get; init; } = string.Empty;
    public string? SourceTable { get; init; }
    public string? SourceQuery { get; init; }
    public string? TemplateId { get; init; }
    public string ErpEntityName { get; init; } = string.Empty;
    public int ExportOrder { get; init; }
    public bool IsOptional { get; init; }
    public string? OrderByClause { get; init; }
    public IReadOnlyList<string> SourceFields { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> TargetColumns { get; init; } = Array.Empty<string>();
}
