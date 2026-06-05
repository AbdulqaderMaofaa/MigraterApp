using System.Data;
using Microsoft.Data.SqlClient;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;
using Migrix.Shared.Exceptions;
using Migrix.Shared.Localization;
using Npgsql;

namespace Migrix.Infrastructure.DataAccess;

public sealed class LegacyDatabaseFactory(IConnectionStringFactory connectionStrings) : ILegacyDatabaseFactory
{
    public IDbConnection CreateConnection(ConnectionConfig config)
    {
        if (!config.IsValid)
            throw new ConnectionFailedException(LocalizedStrings.Get("ErrInvalidConnectionConfig"), "Validation");

        try
        {
            var connectionString = connectionStrings.Build(config);
            return config.Provider switch
            {
                DatabaseProvider.PostgreSql => new NpgsqlConnection(connectionString),
                _ => new SqlConnection(connectionString)
            };
        }
        catch (Exception ex)
        {
            throw new ConnectionFailedException(
                LocalizedStrings.Format("ErrCreateDbConnection", ex.Message), "SqlConnection", ex);
        }
    }

    public  Task<bool> TestConnectionAsync(ConnectionConfig config, CancellationToken ct = default)
    {
        try
        {
            using var connection = CreateConnection(config);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            command.ExecuteScalar();
            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }
}
