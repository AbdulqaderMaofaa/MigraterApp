using Microsoft.Data.SqlClient;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;
using Npgsql;

namespace Migrix.Infrastructure.DataAccess;

public sealed class ConnectionStringFactory : IConnectionStringFactory
{
    public string Build(ConnectionConfig config)
    {
        return config.Provider switch
        {
            DatabaseProvider.PostgreSql => BuildPostgreSql(config),
            _ => BuildSqlServer(config)
        };
    }

    private static string BuildSqlServer(ConnectionConfig config)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = config.Server,
            InitialCatalog = config.Database,
            ConnectTimeout = config.ConnectionTimeoutSeconds,
            TrustServerCertificate = config.TrustServerCertificate,
            Encrypt = config.TrustServerCertificate
                ? SqlConnectionEncryptOption.Mandatory
                : SqlConnectionEncryptOption.Optional
        };

        if (config.TrustedConnection)
            builder.IntegratedSecurity = true;
        else
        {
            builder.UserID = config.UserId;
            builder.Password = config.Password;
        }

        return builder.ConnectionString;
    }

    private static string BuildPostgreSql(ConnectionConfig config)
    {
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = config.Server,
            Database = config.Database,
            Timeout = config.ConnectionTimeoutSeconds
        };

        if (!config.TrustedConnection)
        {
            builder.Username = config.UserId;
            builder.Password = config.Password;
        }

        var connectionString = builder.ConnectionString;
        if (config.TrustedConnection)
            connectionString += ";Integrated Security=true";

        return connectionString;
    }
}
