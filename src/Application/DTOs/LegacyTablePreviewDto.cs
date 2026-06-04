namespace Migrix.Application.DTOs;

public sealed record LegacyTablePreviewDto
{
    public string TableName { get; init; } = string.Empty;
    public string? Schema { get; init; }
    public long RowCount { get; init; }
    public IReadOnlyList<ColumnInfo> Columns { get; init; } = Array.Empty<ColumnInfo>();
    public IReadOnlyList<Dictionary<string, object>> SampleData { get; init; } = Array.Empty<Dictionary<string, object>>();
}

public sealed record ColumnInfo
{
    public string Name { get; init; } = string.Empty;
    public string DataType { get; init; } = string.Empty;
    public int MaxLength { get; init; }
    public bool IsNullable { get; init; }
    public bool IsPrimaryKey { get; init; }
}
