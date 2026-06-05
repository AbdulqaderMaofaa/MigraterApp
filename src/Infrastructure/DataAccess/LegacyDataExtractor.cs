using System.Data;
using System.Data.Common;
using Dapper;
using Microsoft.Data.SqlClient;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Domain.Entities;
using Migrix.Domain.ValueObjects;
using Migrix.Shared.Helpers;
using System.Net.Sockets;

namespace Migrix.Infrastructure.DataAccess;

public sealed class LegacyDataExtractor(
    ILegacyDatabaseFactory dbFactory,
    IConnectionStringFactory connectionStrings) : IDataExtractor
{
    private sealed record TableRow(string Schema, string TableName);

    public async Task<bool> TestConnectionAsync(ConnectionConfig config, CancellationToken ct = default)
    {
        return await dbFactory.TestConnectionAsync(config, ct);
    }

    public async Task<IReadOnlyList<LegacyTableSchema>> GetAvailableTablesAsync(
        ConnectionConfig config, CancellationToken ct = default)
    {
        var sql = config.Provider == DatabaseProvider.PostgreSql
            ? """
              SELECT table_schema AS "Schema", table_name AS "TableName"
              FROM information_schema.tables
              WHERE table_type = 'BASE TABLE'
                AND table_schema NOT IN ('pg_catalog', 'information_schema')
              ORDER BY table_schema, table_name
              """
            : """
              SELECT TABLE_SCHEMA AS [Schema], TABLE_NAME AS TableName
              FROM INFORMATION_SCHEMA.TABLES
              WHERE TABLE_TYPE = 'BASE TABLE'
              ORDER BY TABLE_SCHEMA, TABLE_NAME
              """;

        using var connection = dbFactory.CreateConnection(config);
        connection.Open();

        var tables = await connection.QueryAsync<TableRow>(sql);

        var result = new List<LegacyTableSchema>();

        foreach (var table in tables)
        {
            ct.ThrowIfCancellationRequested();

            var schemaEntity = new LegacyTableSchema(table.TableName) { Schema = table.Schema };
            var columns = await GetColumnInfoAsync(connection, config.Provider, table.Schema, table.TableName);

            foreach (var col in columns)
                schemaEntity.AddColumn(col);

            result.Add(schemaEntity);
        }

        return result;
    }

    public async Task<IReadOnlyList<string>> GetMigrationViewsAsync(
        ConnectionConfig config, IReadOnlyList<string>? allowedViews = null,
        CancellationToken ct = default)
    {
        var sql = config.Provider == DatabaseProvider.PostgreSql
            ? """
              SELECT table_name AS ViewName
              FROM information_schema.views
              WHERE table_schema NOT IN ('pg_catalog', 'information_schema')
                AND table_name LIKE 'vw_Migrix_%'
              ORDER BY table_name
              """
            : """
              SELECT TABLE_NAME AS ViewName
              FROM INFORMATION_SCHEMA.VIEWS
              WHERE TABLE_SCHEMA = 'dbo'
                AND TABLE_NAME LIKE 'vw_Migrix_%'
              ORDER BY TABLE_NAME
              """;

        using var connection = dbFactory.CreateConnection(config);
        connection.Open();

        var views = (await connection.QueryAsync<string>(sql)).ToList();

        if (allowedViews is { Count: > 0 })
        {
            var allowed = allowedViews.ToHashSet(StringComparer.OrdinalIgnoreCase);
            views = [.. views.Where(v => allowed.Contains(v))];
        }

        return views;
    }

    public async Task<IReadOnlyList<Dictionary<string, object>>> ExtractDataAsync(
        ConnectionConfig config, string tableName, int? maxRecords = null,
        int offset = 0, string? orderByClause = null,
        string? sourceQuery = null,
        IProgress<int>? recordProgress = null,
        CancellationToken ct = default)
    {
        using var connection = dbFactory.CreateConnection(config);
        connection.Open();

        var fullTableName = BuildFromSource(tableName, sourceQuery, config.Provider);
        var orderBy = BuildOrderByClause(orderByClause, config.Provider);
        string sql;

        if (config.Provider == DatabaseProvider.PostgreSql)
        {
            sql = $"SELECT * FROM {fullTableName}{orderBy}";
            if (maxRecords.HasValue)
                sql += $" LIMIT {maxRecords.Value}";
            if (offset > 0)
                sql += $" OFFSET {offset}";
        }
        else if (offset > 0)
        {
            var rowOrder = string.IsNullOrWhiteSpace(orderByClause)
                ? "ORDER BY (SELECT NULL)"
                : orderBy.TrimStart();
            if (maxRecords.HasValue)
            {
                sql = $"""
                    SELECT * FROM (
                        SELECT *, ROW_NUMBER() OVER ({rowOrder}) AS __rn
                        FROM {fullTableName}
                    ) AS __sub
                    WHERE __rn > {offset} AND __rn <= {offset + maxRecords.Value}
                    """;
            }
            else
            {
                sql = $"""
                    SELECT * FROM (
                        SELECT *, ROW_NUMBER() OVER ({rowOrder}) AS __rn
                        FROM {fullTableName}
                    ) AS __sub
                    WHERE __rn > {offset}
                    """;
            }
        }
        else
        {
            sql = maxRecords.HasValue
                ? $"SELECT TOP {maxRecords.Value} * FROM {fullTableName}{orderBy}"
                : $"SELECT * FROM {fullTableName}{orderBy}";
        }

        var records = new List<Dictionary<string, object>>();
        using var cmd = (DbCommand)connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.CommandTimeout = 120;

        using var reader = await cmd.ExecuteReaderAsync(ct);
        var columns = new List<string>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                var name = reader.GetName(i);
                if (!name.Equals("__rn", StringComparison.OrdinalIgnoreCase))
                    columns.Add(name);
            }

        int count = 0;
        while (await reader.ReadAsync(ct))
        {
            ct.ThrowIfCancellationRequested();

            var record = new Dictionary<string, object>(columns.Count);
            for (int i = 0; i < columns.Count; i++)
            {
                var value = reader.GetValue(reader.GetOrdinal(columns[i]));
                record[columns[i]] = value == DBNull.Value ? null! : value;
            }

            records.Add(record);
            count++;
            recordProgress?.Report(count);
        }

        return records;
    }

    private static string BuildOrderByClause(string? orderByClause, DatabaseProvider provider)
    {
        if (string.IsNullOrWhiteSpace(orderByClause))
            return string.Empty;

        var parts = orderByClause.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var quoted = parts.Select(p => SqlIdentifierHelper.QuoteIdentifier(p, provider));
        return $" ORDER BY {string.Join(", ", quoted)}";
    }

    public async Task<long> GetRecordCountAsync(ConnectionConfig config, string tableName,
        string? sourceQuery = null,
        CancellationToken ct = default)
    {
        using var connection = dbFactory.CreateConnection(config);
        connection.Open();

        var fromSource = BuildFromSource(tableName, sourceQuery, config.Provider);
        var sql = $"SELECT COUNT(*) FROM {fromSource}";

        var count = await connection.ExecuteScalarAsync<long>(sql);
        return count;
    }

    public async Task<IReadOnlyList<string>> GetExistingTableNamesAsync(
        ConnectionConfig config, IReadOnlyList<string> tableNames, CancellationToken ct = default)
    {
        if (tableNames.Count == 0)
            return Array.Empty<string>();

        using var connection = dbFactory.CreateConnection(config);
        connection.Open();

        var names = tableNames
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (names.Count == 0)
            return Array.Empty<string>();

        var sql = config.Provider == DatabaseProvider.PostgreSql
            ? """
              SELECT table_name AS TableName
              FROM information_schema.tables
              WHERE table_type = 'BASE TABLE'
                AND table_schema NOT IN ('pg_catalog', 'information_schema')
                AND table_name = ANY(@Names)
              """
            : """
              SELECT TABLE_NAME AS TableName
              FROM INFORMATION_SCHEMA.TABLES
              WHERE TABLE_TYPE = 'BASE TABLE'
                AND TABLE_SCHEMA = 'dbo'
                AND TABLE_NAME IN @Names
              """;

        var found = await connection.QueryAsync<string>(sql, new { Names = names });
        return found.ToList();
    }

    private static string BuildFromSource(string tableName, string? sourceQuery, DatabaseProvider provider)
    {
        if (!string.IsNullOrWhiteSpace(sourceQuery))
            return $"({sourceQuery.Trim().TrimEnd(';')}) AS migrix_src";

        return SqlIdentifierHelper.GetQualifiedTableName(tableName, provider);
    }

    private static async Task<IReadOnlyList<LegacyColumnInfo>> GetColumnInfoAsync(
        IDbConnection connection, DatabaseProvider provider, string schema, string tableName)
    {
        const string columnsSql = """
            SELECT
                COLUMN_NAME AS ColumnName,
                DATA_TYPE AS DataType,
                COALESCE(CHARACTER_MAXIMUM_LENGTH, 0) AS MaxLength,
                CASE WHEN IS_NULLABLE = 'YES' THEN 1 ELSE 0 END AS IsNullable,
                0 AS IsPrimaryKey,
                ORDINAL_POSITION AS OrdinalPosition
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = @Schema AND TABLE_NAME = @TableName
            ORDER BY ORDINAL_POSITION
            """;

        var columns = await connection.QueryAsync<LegacyColumnInfo>(columnsSql,
            new { Schema = schema, TableName = tableName });

        var result = columns.ToList();

        var pkSql = provider == DatabaseProvider.PostgreSql
            ? """
              SELECT kcu.column_name AS ColumnName
              FROM information_schema.table_constraints tc
              JOIN information_schema.key_column_usage kcu
                  ON tc.constraint_name = kcu.constraint_name
                 AND tc.table_schema = kcu.table_schema
              WHERE tc.table_schema = @Schema
                AND tc.table_name = @TableName
                AND tc.constraint_type = 'PRIMARY KEY'
              """
            : """
              SELECT COLUMN_NAME AS ColumnName
              FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS TC
              JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE KCU
                  ON TC.CONSTRAINT_NAME = KCU.CONSTRAINT_NAME
                 AND TC.TABLE_SCHEMA = KCU.TABLE_SCHEMA
              WHERE TC.TABLE_SCHEMA = @Schema
                AND TC.TABLE_NAME = @TableName
                AND TC.CONSTRAINT_TYPE = 'PRIMARY KEY'
              """;

        var pkColumns = (await connection.QueryAsync<string>(pkSql,
            new { Schema = schema, TableName = tableName })).ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < result.Count; i++)
        {
            if (pkColumns.Contains(result[i].ColumnName))
            {
                result[i] = new LegacyColumnInfo
                {
                    ColumnName = result[i].ColumnName,
                    DataType = result[i].DataType,
                    MaxLength = result[i].MaxLength,
                    IsNullable = result[i].IsNullable,
                    IsPrimaryKey = true,
                    OrdinalPosition = result[i].OrdinalPosition
                };
            }
        }

        return result;
    }

    public async Task<IReadOnlyList<string>> GetAvailableServersAsync(
        DatabaseProvider provider = DatabaseProvider.SqlServer, CancellationToken ct = default)
    {
        var servers = await Task.Run(() =>
        {
            var list = new List<string>();

            if (provider == DatabaseProvider.PostgreSql)
            {
                list.Add("localhost");
                return list;
            }

            try
            {
                using var udp = new UdpClient();
                udp.EnableBroadcast = true;
                udp.Client.ReceiveTimeout = 1500;
                var req = new byte[] { 0x02 };
                udp.Send(req, req.Length, new System.Net.IPEndPoint(System.Net.IPAddress.Broadcast, 1434));

                var sw = System.Diagnostics.Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 1500)
                {
                    try
                    {
                        if (udp.Available == 0) { System.Threading.Thread.Sleep(100); continue; }
                        var ep = new System.Net.IPEndPoint(System.Net.IPAddress.Any, 0);
                        var resp = udp.Receive(ref ep);
                        if (resp.Length > 0 && resp[0] == 0x05)
                        {
                            var text = System.Text.Encoding.UTF8.GetString(resp);
                            var entries = text.Split('\0', StringSplitOptions.RemoveEmptyEntries);
                            foreach (var entry in entries)
                            {
                                var fields = entry.Split(';');
                                var svr = "";
                                var inst = "";
                                for (int i = 0; i < fields.Length - 1; i += 2)
                                {
                                    if (fields[i].Equals("ServerName", StringComparison.OrdinalIgnoreCase))
                                        svr = fields[i + 1];
                                    else if (fields[i].Equals("InstanceName", StringComparison.OrdinalIgnoreCase))
                                        inst = fields[i + 1];
                                }
                                if (!string.IsNullOrEmpty(svr) && !list.Contains(svr))
                                    list.Add(string.IsNullOrEmpty(inst) ? svr : $@"{svr}\{inst}");
                            }
                        }
                    }
                    catch (Exception uex)
                    {
                        System.Diagnostics.Debug.WriteLine($"UDP receive error: {uex.Message}");
                        break;
                    }
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"UDP discovery error: {ex.Message}"); }

            if (OperatingSystem.IsWindows())
            {
                try
                {
                    using var reg = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL");
                    if (reg != null)
                    {
                        foreach (var name in reg.GetValueNames())
                        {
                            var fullName = name == "MSSQLSERVER" ? System.Environment.MachineName : $@"{System.Environment.MachineName}\{name}";
                            if (!list.Contains(fullName))
                                list.Add(fullName);
                        }
                    }
                }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Registry discovery error: {ex.Message}"); }
            }

            if (list.Count == 0) list.Add("localhost");
            return list;
        }, ct);

        return servers;
    }

    public async Task<IReadOnlyList<string>> GetDatabasesAsync(string server, bool trustedConnection,
        string? userId = null, string? password = null,
        DatabaseProvider provider = DatabaseProvider.SqlServer,
        bool trustServerCertificate = false,
        CancellationToken ct = default)
    {
        var config = new ConnectionConfig
        {
            Server = server,
            Database = provider == DatabaseProvider.PostgreSql ? "postgres" : "master",
            UserId = userId ?? string.Empty,
            Password = password ?? string.Empty,
            TrustedConnection = trustedConnection,
            TrustServerCertificate = trustServerCertificate,
            Provider = provider,
            ConnectionTimeoutSeconds = 15
        };

        var connectionString = connectionStrings.Build(config);
        var databases = new List<string>();

        if (provider == DatabaseProvider.PostgreSql)
        {
            await using var conn = new Npgsql.NpgsqlConnection(connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT datname FROM pg_database WHERE datistemplate = false ORDER BY datname";
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                databases.Add(reader.GetString(0));
        }
        else
        {
            await using var conn = new SqlConnection(connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand("SELECT name FROM sys.databases WHERE state = 0 ORDER BY name", conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                databases.Add(reader.GetString(0));
        }

        return databases;
    }
}
