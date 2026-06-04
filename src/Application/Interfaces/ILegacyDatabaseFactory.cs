using System.Data;
using Migrix.Domain.ValueObjects;

namespace Migrix.Application.Interfaces;

public interface ILegacyDatabaseFactory
{
    IDbConnection CreateConnection(ConnectionConfig config);
    Task<bool> TestConnectionAsync(ConnectionConfig config, CancellationToken ct = default);
}
