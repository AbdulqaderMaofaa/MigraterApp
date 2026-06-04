using Migrix.Domain.ValueObjects;

namespace Migrix.Domain.Entities;

public sealed class MappingProfile(string name, string legacyTableName, string erpEntityName, string templateId)
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = name;
    public string LegacyTableName { get; private set; } = legacyTableName;
    public string ErpEntityName { get; private set; } = erpEntityName;
    public string TemplateId { get; private set; } = templateId;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? ModifiedAt { get; set; }
    public IReadOnlyList<MappingRule> MappingRules => _mappingRules.AsReadOnly();

    private readonly List<MappingRule> _mappingRules = [];

    public void AddRule(MappingRule rule)
    {
        _mappingRules.Add(rule);
        ModifiedAt = DateTime.UtcNow;
    }

    public void RemoveRule(Guid ruleId)
    {
        _mappingRules.RemoveAll(r => r.Id == ruleId);
        ModifiedAt = DateTime.UtcNow;
    }

    public void ClearRules()
    {
        _mappingRules.Clear();
        ModifiedAt = DateTime.UtcNow;
    }

    public void ReorderRules()
    {
        for (int i = 0; i < _mappingRules.Count; i++)
        {
            _mappingRules[i] = new MappingRule(
                _mappingRules[i].SourceField,
                _mappingRules[i].TargetField,
                _mappingRules[i].DataType,
                i,
                _mappingRules[i].DefaultValue,
                _mappingRules[i].IsRequired,
                _mappingRules[i].TransformationExpression)
            { Id = _mappingRules[i].Id };
        }
    }
}
