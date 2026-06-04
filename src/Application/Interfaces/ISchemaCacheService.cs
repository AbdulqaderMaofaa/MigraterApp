using Migrix.Domain.Entities;
using Migrix.Domain.ValueObjects;

namespace Migrix.Application.Interfaces;

public interface ISchemaCacheService
{
    Task<IReadOnlyList<LegacyTableSchema>> GetTablesAsync(
        ConnectionConfig config,
        Func<Task<IReadOnlyList<LegacyTableSchema>>> factory);

    LegacyTableSchema? TryGetTable(string connectionKey, string tableName);
    void Invalidate(string connectionKey);
    void Invalidate(ConnectionConfig config);
    void Clear();
    string BuildKey(ConnectionConfig config);
}
