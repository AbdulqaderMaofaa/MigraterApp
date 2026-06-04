using System.Collections.Concurrent;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;
using Migrix.Domain.ValueObjects;

namespace Migrix.Infrastructure.DataAccess;

public sealed class SchemaCacheService : ISchemaCacheService
{
    private readonly ConcurrentDictionary<string, SchemaCacheEntry> _cache = new();

    public async Task<IReadOnlyList<LegacyTableSchema>> GetTablesAsync(
        ConnectionConfig config,
        Func<Task<IReadOnlyList<LegacyTableSchema>>> factory)
    {
        var key = BuildKey(config);

        if (_cache.TryGetValue(key, out var entry))
            return entry.Tables;

        var tables = await factory();
        _cache[key] = new SchemaCacheEntry(tables, DateTime.UtcNow);
        return tables;
    }

    public LegacyTableSchema? TryGetTable(string connectionKey, string tableName)
    {
        if (!_cache.TryGetValue(connectionKey, out var entry))
            return null;

        return entry.Tables.FirstOrDefault(t =>
            t.TableName.Equals(tableName, StringComparison.OrdinalIgnoreCase));
    }

    public void Invalidate(string connectionKey)
    {
        _cache.TryRemove(connectionKey, out _);
    }

    public void Invalidate(ConnectionConfig config)
    {
        Invalidate(BuildKey(config));
    }

    public void Clear()
    {
        _cache.Clear();
    }

    public string BuildKey(ConnectionConfig config)
    {
        return $"{config.Provider}:{config.Server}:{config.Database}";
    }

    private sealed record SchemaCacheEntry(
        IReadOnlyList<LegacyTableSchema> Tables,
        DateTime CachedAt);
}
