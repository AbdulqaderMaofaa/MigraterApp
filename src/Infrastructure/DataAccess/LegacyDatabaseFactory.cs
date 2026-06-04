using System.Data;
using Microsoft.Data.SqlClient;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;
using Migrix.Shared.Exceptions;
using Npgsql;

namespace Migrix.Infrastructure.DataAccess;

public sealed class LegacyDatabaseFactory : ILegacyDatabaseFactory
{
    public IDbConnection CreateConnection(ConnectionConfig config)
    {
        if (!config.IsValid)
            throw new ConnectionFailedException("Invalid connection configuration.", "Validation");

        try
        {
            return config.Provider switch
            {
                DatabaseProvider.PostgreSql => new NpgsqlConnection(config.ConnectionString),
                _ => new SqlConnection(config.ConnectionString)
            };
        }
        catch (Exception ex)
        {
            throw new ConnectionFailedException(
                $"Failed to create database connection: {ex.Message}", "SqlConnection", ex);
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
