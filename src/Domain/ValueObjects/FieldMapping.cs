namespace Migrix.Domain.ValueObjects;

public sealed record FieldMapping
{
    public string SourceField { get; init; } = string.Empty;
    public string TargetField { get; init; } = string.Empty;
    public string? TransformationExpression { get; init; }
    public string? DefaultValue { get; init; }
    public bool IsRequired { get; init; }
    public int OrdinalPosition { get; init; }
}
