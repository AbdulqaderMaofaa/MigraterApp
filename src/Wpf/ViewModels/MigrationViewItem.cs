namespace Migrix.Wpf.ViewModels;

public sealed class MigrationViewItem
{
    public string ViewName { get; init; } = string.Empty;
    public string ProfileName { get; init; } = string.Empty;
    public string ErpEntityName { get; init; } = string.Empty;
    public string? TemplateId { get; init; }
    public Guid? MappingProfileId { get; init; }
    public bool IsOptional { get; init; }

    public string DisplayName => string.IsNullOrWhiteSpace(ProfileName)
        ? ViewName
        : $"{ViewName} — {ProfileName}";

    public override string ToString() => DisplayName;
}
