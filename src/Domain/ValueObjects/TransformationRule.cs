using Migrix.Domain.Enums;

namespace Migrix.Domain.ValueObjects;

public sealed record TransformationRule
{
    public string RuleName { get; init; } = string.Empty;
    public string Expression { get; init; } = string.Empty;
    public MappingDataType SourceType { get; init; }
    public MappingDataType TargetType { get; init; }
    public string DefaultValue { get; init; } = string.Empty;
    public bool IsRequired { get; init; }
    public string? FormatPattern { get; init; }
    public Dictionary<string, string>? LookupTable { get; init; }
}
