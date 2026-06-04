namespace Migrix.Application.DTOs;

public sealed record MappingConfigurationDto
{
    public string ProfileName { get; init; } = string.Empty;
    public string LegacyTableName { get; init; } = string.Empty;
    public string ErpEntityName { get; init; } = string.Empty;
    public string TemplateId { get; init; } = string.Empty;
    public string? Description { get; init; }
    public IReadOnlyList<FieldMappingDto> FieldMappings { get; init; } = Array.Empty<FieldMappingDto>();
}

public sealed class FieldMappingDto
{
    public string SourceField { get; set; } = string.Empty;
    public string TargetField { get; set; } = string.Empty;
    public string DataType { get; set; } = "String";
    public string? DefaultValue { get; set; }
    public bool IsRequired { get; set; }
    public string? TransformationExpression { get; set; }
    public int OrdinalPosition { get; set; }
}
