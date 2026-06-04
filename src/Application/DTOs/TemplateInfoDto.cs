namespace Migrix.Application.DTOs;

public sealed record TemplateInfoDto
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public string? Description { get; init; }
    public IReadOnlyList<string> Sheets { get; init; } = Array.Empty<string>();
    public IReadOnlyList<TemplateFieldDto> Fields { get; init; } = Array.Empty<TemplateFieldDto>();
}

public sealed record TemplateFieldDto
{
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public bool Required { get; init; }
    public int? MaxLength { get; init; }
    public string? Description { get; init; }
}
