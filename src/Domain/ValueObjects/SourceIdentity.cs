namespace Migrix.Domain.ValueObjects;

public sealed record SourceIdentity
{
    public string Server { get; init; } = string.Empty;
    public string Database { get; init; } = string.Empty;
    public string TableName { get; init; } = string.Empty;
    public string? ErpEntity { get; init; }
    public string? TemplateId { get; init; }
}
