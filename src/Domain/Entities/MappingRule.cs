using Migrix.Domain.Enums;

namespace Migrix.Domain.Entities;

public sealed class MappingRule(string sourceField, string targetField, MappingDataType dataType,
    int ordinalPosition, string? defaultValue = null, bool isRequired = false,
    string? transformationExpression = null)
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string SourceField { get; private set; } = sourceField;
    public string TargetField { get; private set; } = targetField;
    public MappingDataType DataType { get; private set; } = dataType;
    public int OrdinalPosition { get; private set; } = ordinalPosition;
    public string? DefaultValue { get; private set; } = defaultValue;
    public bool IsRequired { get; private set; } = isRequired;
    public string? TransformationExpression { get; private set; } = transformationExpression;
}
