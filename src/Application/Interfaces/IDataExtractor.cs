using Migrix.Domain.Entities;
using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;

namespace Migrix.Application.Interfaces;

public interface IDataExtractor
{
    Task<IReadOnlyList<LegacyTableSchema>> GetAvailableTablesAsync(ConnectionConfig config,
        CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetMigrationViewsAsync(ConnectionConfig config,
        IReadOnlyList<string>? allowedViews = null, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetExistingTableNamesAsync(ConnectionConfig config,
        IReadOnlyList<string> tableNames, CancellationToken ct = default);
    Task<IReadOnlyList<Dictionary<string, object>>> ExtractDataAsync(ConnectionConfig config,
        string tableName, int? maxRecords = null, int offset = 0,
        string? orderByClause = null,
        string? sourceQuery = null,
        IProgress<int>? recordProgress = null, CancellationToken ct = default);
    Task<long> GetRecordCountAsync(ConnectionConfig config, string tableName,
        string? sourceQuery = null,
        CancellationToken ct = default);
    Task<bool> TestConnectionAsync(ConnectionConfig config, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetAvailableServersAsync(DatabaseProvider provider = DatabaseProvider.SqlServer, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetDatabasesAsync(string server, bool trustedConnection,
        string? userId = null, string? password = null,
        DatabaseProvider provider = DatabaseProvider.SqlServer,
        bool trustServerCertificate = false,
        CancellationToken ct = default);
}
