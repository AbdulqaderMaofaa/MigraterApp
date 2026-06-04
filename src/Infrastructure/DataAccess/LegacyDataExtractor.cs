using System.Data;
using System.Data.Common;
using Dapper;
using Microsoft.Data.SqlClient;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Domain.Entities;
using Migrix.Domain.ValueObjects;
using Migrix.Shared.Exceptions;
using System.Net.Sockets;

namespace Migrix.Infrastructure.DataAccess;

public sealed class LegacyDataExtractor(ILegacyDatabaseFactory dbFactory) : IDataExtractor
{
    private const int DefaultPageSize = 1000;

    public async Task<bool> TestConnectionAsync(ConnectionConfig config, CancellationToken ct = default)
    {
        return await dbFactory.TestConnectionAsync(config, ct);
    }

    public async Task<IReadOnlyList<LegacyTableSchema>> GetAvailableTablesAsync(
        ConnectionConfig config, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT 
                TABLE_SCHEMA as [Schema],
                TABLE_NAME as TableName
            FROM INFORMATION_SCHEMA.TABLES 
            WHERE TABLE_TYPE = 'BASE TABLE'
            ORDER BY TABLE_SCHEMA, TABLE_NAME";

        using var connection = dbFactory.CreateConnection(config);
        connection.Open();

        var tables = await connection.QueryAsync<(string Schema, string Name)>(sql);

        var result = new List<LegacyTableSchema>();

        foreach (var (schema, name) in tables)
        {
            ct.ThrowIfCancellationRequested();

            var schemaEntity = new LegacyTableSchema(name) { Schema = schema };
            var columns = await GetColumnInfoAsync(connection, schema, name);

            foreach (var col in columns)
                schemaEntity.AddColumn(col);

            result.Add(schemaEntity);
        }

        return result;
    }

    public async Task<IReadOnlyList<Dictionary<string, object>>> ExtractDataAsync(
        ConnectionConfig config, string tableName, int? maxRecords = null,
        int offset = 0, IProgress<int>? recordProgress = null,
        CancellationToken ct = default)
    {
        using var connection = dbFactory.CreateConnection(config);
        connection.Open();

        var fullTableName = GetQualifiedTableName(tableName, config.Provider);
        string sql;
        if (config.Provider == DatabaseProvider.PostgreSql)
        {
            sql = $"SELECT * FROM {fullTableName}";
            if (maxRecords.HasValue)
                sql += $" LIMIT {maxRecords.Value}";
            if (offset > 0)
                sql += $" OFFSET {offset}";
        }
        else
        {
            sql = maxRecords.HasValue
                ? $"SELECT TOP {maxRecords.Value} * FROM {fullTableName}"
                : $"SELECT * FROM {fullTableName}";

            if (offset > 0)
            {
                sql = maxRecords.HasValue
                    ? $"SELECT * FROM (SELECT *, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS __rn FROM {fullTableName}) AS __sub WHERE __rn > {offset} AND __rn <= {offset + maxRecords.Value}"
                    : $"SELECT * FROM (SELECT *, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS __rn FROM {fullTableName}) AS __sub WHERE __rn > {offset}";
            }
        }

        var records = new List<Dictionary<string, object>>();
        using var cmd = (DbCommand)connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.CommandTimeout = 120;

        using var reader = await cmd.ExecuteReaderAsync(ct);
        var columns = new List<string>();
        for (int i = 0; i < reader.FieldCount; i++)
            columns.Add(reader.GetName(i));

        int count = 0;
        while (await reader.ReadAsync(ct))
        {
            ct.ThrowIfCancellationRequested();

            var record = new Dictionary<string, object>(columns.Count);
            for (int i = 0; i < columns.Count; i++)
            {
                var value = reader.GetValue(i);
                record[columns[i]] = value == DBNull.Value ? null! : value;
            }

            records.Add(record);
            count++;
            recordProgress?.Report(count);
        }

        return records;
    }

    public async Task<long> GetRecordCountAsync(ConnectionConfig config, string tableName,
        CancellationToken ct = default)
    {
        using var connection = dbFactory.CreateConnection(config);
        connection.Open();

        var fullName = GetQualifiedTableName(tableName, config.Provider);
        var sql = $"SELECT COUNT(*) FROM {fullName}";

        var count = await connection.ExecuteScalarAsync<long>(sql);
        return count;
    }

    private static async Task<IReadOnlyList<LegacyColumnInfo>> GetColumnInfoAsync(
        IDbConnection connection, string schema, string tableName)
    {
        const string sql = @"
            SELECT 
                COLUMN_NAME AS ColumnName,
                DATA_TYPE AS DataType,
                COALESCE(CHARACTER_MAXIMUM_LENGTH, 0) AS MaxLength,
                CASE WHEN IS_NULLABLE = 'YES' THEN 1 ELSE 0 END AS IsNullable,
                0 AS IsPrimaryKey,
                ORDINAL_POSITION AS OrdinalPosition
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = @Schema AND TABLE_NAME = @TableName
            ORDER BY ORDINAL_POSITION";

        var columns = await connection.QueryAsync<LegacyColumnInfo>(sql,
            new { Schema = schema, TableName = tableName });

        var result = columns.ToList();

        var pkSql = @"
            SELECT COLUMN_NAME
            FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS TC
            JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE KCU
                ON TC.CONSTRAINT_NAME = KCU.CONSTRAINT_NAME
            WHERE TC.TABLE_SCHEMA = @Schema 
              AND TC.TABLE_NAME = @TableName
              AND TC.CONSTRAINT_TYPE = 'PRIMARY KEY'";

        var pkColumns = (await connection.QueryAsync<string>(pkSql,
            new { Schema = schema, TableName = tableName })).ToHashSet();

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
                var udp = new  UdpClient
                {
                    EnableBroadcast = true
                };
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
                    catch (Exception uex) { System.Diagnostics.Debug.WriteLine($"UDP receive error: {uex.Message}"); break; }
                }
                udp.Dispose();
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

    private static string? ParseSsrpResponse(byte[] data)
    {
        if (data.Length < 3 || data[0] != 0x05)
            return null;

        var parts = System.Text.Encoding.UTF8.GetString(data, 0, data.Length).Split(';');
        if (parts.Length < 2)
            return null;

        var serverName = parts[0].Trim('\\');
        var instanceName = parts.Length > 2 ? parts[2].Trim() : "";
        return string.IsNullOrEmpty(instanceName) ? serverName : $@"{serverName}\{instanceName}";
    }

    public async Task<IReadOnlyList<string>> GetDatabasesAsync(string server, bool trustedConnection,
        string? userId = null, string? password = null,
        DatabaseProvider provider = DatabaseProvider.SqlServer, CancellationToken ct = default)
    {
        var databases = new List<string>();

        if (provider == DatabaseProvider.PostgreSql)
        {
            Npgsql.NpgsqlConnection conn;
            if (trustedConnection)
            {
                conn = new Npgsql.NpgsqlConnection($"Host={server};Database=postgres;Integrated Security=true;Timeout=5");
            }
            else
            {
                var npgBuilder = new Npgsql.NpgsqlConnectionStringBuilder
                {
                    Host = server ?? "",
                    Database = "postgres",
                    Username = userId ?? "postgres",
                    Password = password ?? "",
                    Timeout = 5
                };
                conn = new Npgsql.NpgsqlConnection(npgBuilder.ConnectionString);
            }
            using (conn)
            {
                await conn.OpenAsync(ct);
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT datname FROM pg_database WHERE datistemplate = false ORDER BY datname";
                using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    databases.Add(reader.GetString(0));
            }
        }
        else
        {
            var builder = new SqlConnectionStringBuilder
            {
                DataSource = server ?? "",
                ConnectTimeout = 5,
                TrustServerCertificate = true
            };
            if (trustedConnection)
                builder["Integrated Security"] = true;
            else
            {
                builder["User ID"] = userId ?? "";
                builder["Password"] = password ?? "";
            }

            using var conn = new SqlConnection(builder.ConnectionString);
            await conn.OpenAsync(ct);
            using var cmd = new SqlCommand("SELECT name FROM sys.databases WHERE state = 0 ORDER BY name", conn);
            using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                databases.Add(reader.GetString(0));
        }

        return databases;
    }

    private static string GetQualifiedTableName(string tableName, DatabaseProvider provider)
    {
        if (tableName.Contains('.'))
            return tableName;

        return provider == DatabaseProvider.PostgreSql
            ? $"\"public\".\"{tableName}\""
            : $"[dbo].[{tableName}]";
    }
}
