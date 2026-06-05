using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;

namespace Migrix.Application.DTOs;

public sealed record MigrationRequest
{
    public string JobName { get; set; } = string.Empty;
    public ConnectionConfig ConnectionConfig { get; set; } = default!;
    public string LegacyTableName { get; set; } = string.Empty;
    public string ErpEntityName { get; set; } = string.Empty;
    public string? TemplateId { get; set; }
    public Guid? MappingProfileId { get; set; }
    public IReadOnlyList<FieldMappingDto>? InlineFieldMappings { get; set; }
    public ExportMode ExportMode { get; set; } = ExportMode.LocalFile;
    public ExportScope ExportScope { get; set; } = ExportScope.SingleEntity;
    public bool IncludeOptionalSources { get; set; }
    public IReadOnlyList<string>? BulkSourceIds { get; set; }
    public string? OutputDirectory { get; set; }
    public string? ApiBaseUrl { get; set; }
    public int? MaxRecords { get; set; }
    public bool PreviewOnly { get; set; }
}
