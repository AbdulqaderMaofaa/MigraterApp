namespace Migrix.Domain.Entities;

public sealed class LegacyTableSchema(string tableName)
{
    public string TableName { get; init; } = tableName;
    public string? Schema { get; init; }
    public string? Description { get; init; }
    public long RowCount { get; init; }
    public IReadOnlyList<LegacyColumnInfo> Columns => _columns.AsReadOnly();

    private readonly List<LegacyColumnInfo> _columns = [];

    public void AddColumn(LegacyColumnInfo column)
    {
        _columns.Add(column);
    }
}

public sealed class LegacyColumnInfo
{
    public string ColumnName { get; init; } = string.Empty;
    public string DataType { get; init; } = string.Empty;
    public int MaxLength { get; init; }
    public bool IsNullable { get; init; }
    public bool IsPrimaryKey { get; init; }
    public int OrdinalPosition { get; init; }
}
